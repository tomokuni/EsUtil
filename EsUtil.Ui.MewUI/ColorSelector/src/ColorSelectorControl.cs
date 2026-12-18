using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using EsUtil.Feature.ColorSelector;
using EsUtil.Platform.Core.Palette;
using EsUtil.Ui.MewUI.ColorSelector.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using DrawingColor = System.Drawing.Color;
using MewColor = Aprillz.MewUI.Color;

namespace EsUtil.Ui.MewUI.ColorSelector;

/// <summary>色を選ぶコントロール（色名の入力・一覧からの選択・カラーピッカー）。</summary>
/// <remarks>
/// <b>規則の所有者はコアである</b>: 受理する入力（色名・16 進・<c>+{n}%</c>）、色名の表、保存値（<c>#AARRGGBB</c>）と
/// 画面表示（<c>{色}+{不透明度%}</c>）、並び順、入力の妥当性は
/// <see cref="EsUtil.Platform.Core.Palette"/>（<see cref="ColorString"/> / <see cref="ColorEntry"/> /
/// <see cref="ColorValidation"/>）が単一所有する。 本クラスは MewUI の要素の組み立てと、
/// 入力と状態の同期だけを行う（AvaloniaUI 版・WinUI 3 版と同じ意味の値になる）。<br/>
/// <b>入力欄は標準の ComboBox を使う</b>: 自前の枠・▼・… のボタン・区切りの線を作らず、コンボボックスの
/// 枠と展開ボタンをそのまま使う。 入力欄の左には**現在色の四角**を重ねて「■ + 色名」に見せる
/// （標準の入力欄は文字しか出せないため。 文字は四角の右から始まるよう左の余白を空ける）。 **展開ボタン（右端 30 DIP）の押下を自前で受けて標準の一覧を開かせず**、
/// タブ付きのポップアップを出す（開いてから閉じる方式は開閉が往復して一覧が出ない。 AvaloniaUI 版と同じ）。
/// 表示は押下の処理の後（<c>Dispatcher.BeginInvoke</c>）へ回す。 キーボードの
/// Alt+↓ / F4 でも同じ一覧を出す。<br/>
/// <b>編集できる入力欄は MewUI の ComboBox に無い</b>: MewUI 0.22.1 の <c>ComboBox</c> は読み取り専用の
/// 選択表示だけで、AvaloniaUI 版の <c>IsEditable</c> に当たる API を持たない。 そのため
/// <b>ComboBox の選択表示の上へ、枠も背景も持たない <see cref="TextBox"/> を重ねて文字の入力と表示を担わせる</b>
/// （最小限の代替。 コンボボックス側は項目を持たず、枠と展開ボタンだけを描く）。<br/>
/// <b>一覧はタブ付きのポップアップ</b>（自前の <see cref="Popup"/>）。 <b>カラーピッカーは
/// <see cref="ColorPicker"/></b> のドロップダウンを使う。 MewUI の <see cref="ColorPicker"/> は
/// 中身をポップアップへ埋め込めないため、タブを選ぶと一覧を閉じてからピッカーを開く
/// （2 つのポップアップを重ねると上のものが入力を奪う）。<br/>
/// <b>ツールチップ</b>: 入力欄には「色名+不透明度」と「<c>#AARRGGBB</c>」の 2 行を出す。<br/>
/// <b>一覧のタブ</b>: 表示の設定（<see cref="ShowRepresentativeTab"/> / <see cref="ShowNamedColorTab"/> /
/// <see cref="ShowThemeColorTab"/> / <see cref="ShowPickerTab"/> / <see cref="ShowCustomTabs"/>）、
/// 表示モード（<see cref="RepresentativeViewMode"/> / <see cref="NamedViewMode"/>）と
/// <see cref="CustomTabs"/> からタブを作り、
/// 開くたびに作り直す（空のタブは作らない）。 **タブの中身は選んだものだけを作る**（開いていない
/// カラーピッカーのタブを作らない）。 タブが 1 つだけのときは <see cref="ShowTabTitles"/> で
/// 題名の行を隠せる。 一覧を開いてもコントロールの幅は変えない（一覧だけを、タブの行・項目の
/// うち最も広い幅へ広げ、コントロールの幅は一覧へ引き継がない）。 一覧はポップアップの幅いっぱいに置き、**スクロール バーを右端へ**そろえる。
/// タブの行は**表示中のタブへ一覧の幅を均等割り**するため、非表示タブを残りへ配分しない。
/// </remarks>
public sealed class ColorSelectorControl : Grid
{
    /// <summary>標準のコンボボックスの展開ボタンの幅（DIP）。 右端のこの範囲の押下を自前で扱う。</summary>
    private const double ToggleAreaWidth = 30.0;

    /// <summary>MewUI の ComboBox の展開ボタンの幅（DIP。 入力欄が矢印へ重ならないように空ける）。</summary>
    private const double ArrowAreaWidth = 22.0;

    /// <summary>入力欄の左に出す現在色の四角の一辺（DIP）。</summary>
    private const double CurrentColorSwatchSize = 12.0;

    /// <summary>現在色の四角と文字の間の余白（DIP）。</summary>
    private const double CurrentColorSwatchGap = 5.0;

    /// <summary>現在色の四角の左の余白（DIP。 コンボボックスの枠の内側に置く）。</summary>
    private const double CurrentColorSwatchMargin = 7.0;

    /// <summary>入力欄の文字を右へ寄せる幅（DIP。 四角の分だけ空ける）。</summary>
    private const double TextLeftIndent = CurrentColorSwatchMargin + CurrentColorSwatchSize + CurrentColorSwatchGap;

    /// <summary>テキスト入力の最小幅（DIP）。</summary>
    /// <summary>テキスト入力の最小幅（DIP）。 指定した幅が小さいときは縮める（書式バーのように狭い欄でも収める）。</summary>
    private const double TextBoxMinWidth = 40.0;

    /// <summary>タブ題名の幅を推定するときに 1 文字へ与える幅（DIP）。</summary>
    private const double CategoryTabFallbackCharacterWidth = 7.0;

    /// <summary>タブ題名の左右の余白（DIP）。</summary>
    private const double CategoryTabHorizontalPadding = ColorSelectorMetrics.CategoryTabHorizontalPadding;

    /// <summary>タブとタブの間の余白（DIP）。</summary>
    private const double TabSpacing = ColorSelectorMetrics.TabSpacing;

    /// <summary>タブの行の右端に置く設定（歯車）ボタンの幅（DIP）。</summary>
    private const double SettingsButtonWidth = ColorSelectorMetrics.TabSettingsButtonWidth;

    /// <summary>設定タブの 1 行の高さ（DIP）。</summary>
    private const double SettingsRowHeight = 26;

    /// <summary>設定タブの行と行の間の余白（DIP）。</summary>
    private const double SettingsRowSpacing = 2;

    /// <summary>設定タブで行の並び替えを始める移動量（DIP）。</summary>
    private const double SettingsDragThreshold = 4;

    /// <summary>色の四角の一辺（DIP。 格子のセル）。</summary>
    private const double SwatchCellSize = ColorSelectorMetrics.SwatchCellSize;

    /// <summary>格子の中の色の四角の一辺（DIP）。</summary>
    private const double SwatchSize = 20.0;

    /// <summary>一覧の最大の高さ（DIP）。 格子のタブには効かない（格子はスクロールしない）。</summary>
    private const double ListMaxHeight = 360.0;

    /// <summary>一覧（ポップアップ）の中身と枠の間の余白（左右・DIP）。</summary>
    private const double PopupSidePadding = 10;

    /// <summary>一覧（ポップアップ）の中身と枠の間の余白（上下・DIP）。</summary>
    private const double PopupEdgePadding = 6;

    /// <summary>一覧の幅に足す余白（DIP。 枠と、行の文字が端に接しないための余裕）。</summary>
    /// <remarks>行の実寸と項目の余白は実測値であり、端数だけで足りない分を本値が補う。</remarks>
    private const double ListWidthAllowance = 8.0;

    /// <summary>テーマの文字サイズを解決できない場合に使う文字サイズ（DIP）。</summary>
    private const double FallbackFontSize = 12.0;

    /// <summary>直近に開いた一覧のタブの識別子（次に開いたときに同じタブから始める）。</summary>
    private string? _listTabKey;

    /// <summary>タブの表示・非表示と並び順の実効設定（利用可能なタブ・API の基準の並び・共有設定を当てはめた結果）。</summary>
    private ColorSelectorTabSettings _tabSettings = ColorSelectorTabSettings.Empty;

    /// <summary><c>Tag</c> が無いときに使うインスタンス固有の生の設定。</summary>
    private ColorSelectorTabSettings _localTabSettings = ColorSelectorTabSettings.Empty;

    /// <summary>API が指定するタブの基準の並び順。</summary>
    private IReadOnlyList<string> _tabOrder = [];

    /// <summary>設定タブ（歯車ボタン）を表示するかどうか。</summary>
    private bool _showSettingsTab = true;

    /// <summary>設定タブで並べ替えを許可するかどうか。</summary>
    private bool _allowTabReorder = true;

    /// <summary>共有設定の購読。</summary>
    private IDisposable? _tabSettingsSubscription;

    /// <summary>共有設定を購読している <c>Tag</c>。</summary>
    private object? _subscribedTabTag;

    /// <summary>自分自身の変更による共有設定の通知を無視するかどうか。</summary>
    private bool _changingOwnTabSettings;

    /// <summary>一覧に設定タブ（歯車ボタンから開くタブ）を表示しているかどうか。</summary>
    private bool _settingsOpen;

    /// <summary>設定タブ（歯車ボタンから開くタブ）の中身の入れ物。</summary>
    private readonly Grid _settingsPanel = new();

    /// <summary>タブの行の右端に置く設定（歯車）ボタン。</summary>
    private readonly ToggleButton _settingsButton;

    /// <summary>設定タブを表示しているかどうかを取得する（テストおよび内部配線用）。</summary>
    internal bool IsSettingsOpen => _settingsOpen;

    /// <summary>タブの状態を自分で書いている間かどうか（自分で書いた通知で往復しないようにする）。</summary>
    private bool _switchingTabs;

    /// <summary>表示モードの状態を自分で書いている間かどうか（自分で書いた通知で往復しないようにする）。</summary>
    private bool _switchingViewModes;

    /// <summary>一覧の選択をプログラムから書いている間かどうか（利用者の選択として扱わない）。</summary>
    private bool _selecting;

    /// <summary>タブの中身（リスト・格子）の選択状態を現在の色へ合わせる処理（タブの位置ごと）。</summary>
    private readonly Dictionary<int, Action> _selectionUpdaters = new();

    /// <summary>一覧の上部のタブの入れ物（開くたびに中身を作り直す。 タブへ幅を均等割りする）。</summary>
    private readonly Grid _tabStrip;

    /// <summary>一覧の上部のタブのボタン（<see cref="_tabStrip"/> の中身と同じ並び）。</summary>
    private readonly List<ToggleButton> _tabButtons = [];

    /// <summary>表示中のタブの中身の入れ物（タブごとの要素を重ね、1 つだけ表示する）。</summary>
    private readonly Grid _body;

    /// <summary>表示中のタブの中身の入れ物（タブごとに重ね、1 つだけ表示する）。</summary>
    /// <remarks>
    /// <b>中身は開いたときに作る</b>: 全タブの中身を先に作ると、カラーピッカーのタブを開いていないのに
    /// ピッカーのログ（色の選択を開きました）まで出す。 表示するタブの入れ物だけを作り、中身は
    /// <see cref="ApplyTab"/> が最初に表示するときに 1 回だけ作る。
    /// </remarks>
    private readonly List<Grid> _tabSlots = [];

    /// <summary>表示中のタブ（<see cref="RefreshList"/> が作り直す）。</summary>
    private readonly List<ColorSelectorTabSpec> _tabs = [];

    /// <summary>直近に決めた一覧の幅（DIP。 <see cref="RefreshList"/> が決め、タブの中身が使う）。</summary>
    /// <remarks>
    /// <b>幅は中身を作る前に決める</b>: 後から広げると、一覧（とスクロール バー）がポップアップの
    /// 途中に残ったままになる（タブの行だけが広いとき）。
    /// </remarks>
    private double _listWidth;

    /// <summary>一覧の 1 行（色の四角 + 名前）を作るテンプレート。</summary>
    /// <remarks>
    /// 名前だけを並べると選ぶ色が分からないため、他 UI と同じく色の四角を添える<br/>
    /// （値は保存値（<c>#AARRGGBB</c> または色名）であり、四角の色はその値から解決する）。<br/>
    /// <b>文字サイズを明示する</b>: 画面へ付いていない行を測ると既定の文字サイズで測ってしまい、<br/>
    /// 実際に並ぶ行より広い幅を要求する。<br/>
    /// 実測と表示を同じ大きさにするため、テーマの文字サイズを渡す（他 UI の一覧もテーマの文字サイズで並ぶ）。
    /// </remarks>
    private readonly IDataTemplate _itemTemplate;

    /// <summary>検証エラーの枠線の色（他の UI と同じ赤）。</summary>
    private static readonly MewColor s_errorColor = MewColor.FromRgb(0xFF, 0x00, 0x00);

    /// <summary>入力欄と展開ボタンを持つ標準のコンボボックス（枠と矢印を担う）。</summary>
    private readonly ComboBox _combo;

    /// <summary>色文字列の入力と表示を担うテキスト入力（コンボボックスの文字の位置へ重ねる）。</summary>
    private readonly TextBox _text;

    /// <summary>入力欄の左に出す現在色の四角（「■ + 色名」に見せる）。</summary>
    private readonly Border _swatch;

    /// <summary>標準のコンボボックスの右端に重ねる透明な展開操作領域。</summary>
    private readonly Border _toggleArea;

    /// <summary>カラーピッカー（自身のドロップダウンを開くためのアンカーを兼ねる）。</summary>
    private readonly ColorPicker _picker;

    /// <summary>ポップアップの中身（タブの行 + 選択中のタブの中身）。</summary>
    private readonly StackPanel _listPanel;

    /// <summary>一覧の枠（地色・枠線・角の丸みをコンボボックスと同じにする）。</summary>
    private readonly Border _popupFrame;

    /// <summary>一覧のポップアップ（MewUI のポップアップ）。</summary>
    /// <remarks>
    /// <b>内側の操作で閉じない</b>: <c>StaysOpen = false</c> にすると、ポップアップ内のボタンを押しただけで
    /// フォーカスが動いて閉じてしまう（実測。 表示モードを切り替えられない）。 閉じる条件は
    /// 所有ウィンドウの外側の押下と、所有ウィンドウの非アクティブ化で自前に行う。
    /// </remarks>
    private readonly Popup _listPopup = new()
    {
        StaysOpen = true,
    };

    /// <summary>一覧を閉じる条件を登録した所有ウィンドウ。</summary>
    private Window? _dismissOwner;

    /// <summary>次に届く所有ウィンドウの押下を「外側の押下」として扱わないかどうか（自分の展開ボタン用）。</summary>
    private bool _suppressOwnerDismiss;

    /// <summary>リストと色の四角の格子を切り替えるセグメント。</summary>
    private readonly Grid _viewModeSegment;

    /// <summary>リスト表示のセグメント ボタン。</summary>
    private readonly ToggleButton _listViewButton;

    /// <summary>色の四角の格子表示のセグメント ボタン。</summary>
    private readonly ToggleButton _swatchViewButton;

    /// <summary>入力の反映中かどうか（入力と状態の往復でイベントが循環するのを防ぐ）。</summary>
    private bool _applying;

    /// <summary>色の変更ログを抑止している間かどうか（ピッカーの操作中）。</summary>
    private bool _suppressColorLog;

    /// <summary>ピッカーを開いた時点の色（閉じたときに 1 回だけ記録する）。</summary>
    private string? _pickerLogStartColor;

    /// <summary>ピッカーのドロップダウンが開いたことを観測したかどうか。</summary>
    private bool _pickerOpenObserved;

    /// <summary>ピッカーの開閉を観測している所有ウィンドウ。</summary>
    private Window? _pickerObservedOwner;

    /// <summary>内部ロガー。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>ログの接頭辞（null は既定値を使う）。</summary>
    private string? _logPrefix;

    /// <summary>現在の色（保存値）。</summary>
    private string _selectedColor = "#FFFFFFFF";

    /// <summary>一覧の並び順。</summary>
    private ColorSortMode _colorSortMode = ColorSortMode.ByHue;

    /// <summary>テキスト部の表記。</summary>
    private ColorTextFormat _textFormat = ColorTextFormat.NameWithAlpha;

    /// <summary>代表色タブの表示モード。</summary>
    private ColorSelectorViewMode _representativeViewMode = ColorSelectorViewMode.SwatchGrid;

    /// <summary>色名タブの表示モード。</summary>
    private ColorSelectorViewMode _namedViewMode = ColorSelectorViewMode.List;

    /// <summary>入力が無効なときに枠線を赤くするかどうか。</summary>
    private bool _highlightBorderOnError;

    /// <summary>選択中のテーマの色の識別子（例: <c>背景</c>）。 テーマの色でない場合は null。</summary>
    private string? _selectedThemeColor;

    /// <summary>選択中の色（保存値の文字列）が変わったときに発生する。</summary>
    public event EventHandler? SelectedColorChanged;

    /// <summary>一覧・カラーピッカーで色を確定したときに発生する。</summary>
    /// <remarks>
    /// <b>同じ色を選び直したときも発生する</b>: 文字単位で色が混ざった範囲を一律にそろえる用途では、
    /// <see cref="SelectedColorChanged"/> の変更（同じ値では通知されない）だけでは足りない。<br/>
    /// 入力欄へ打ち込んだ場合は発生しない（確定はフォーカスを外したとき）。
    /// </remarks>
    public event EventHandler? ColorApplied;

    /// <summary>コントロールを生成する。</summary>
    /// <remarks>
    /// <b>入力欄は標準のコンボボックス + 文字入力</b>: コンボボックスが枠と展開ボタンを描き、
    /// その文字の位置へ枠も背景も持たないテキスト入力を重ねる（MewUI の ComboBox に編集可が無いため）。
    /// 展開ボタンを押すと、標準の一覧の代わりにタブ付きのポップアップを出す。
    /// </remarks>
    public ColorSelectorControl()
    {
        _text = new TextBox
        {
            Text = "White",
            MinWidth = TextBoxMinWidth,
            BorderThickness = 0,
            CornerRadius = 0,
            Background = MewColor.Transparent,
            Padding = new Thickness(TextLeftIndent, 0, 0, 0),
            // MewUI の TextBox は文字を自分の領域の下寄りに描くため、四角の中心と文字の中心が
            // そろう分だけ上へ寄せる
            Margin = new Thickness(0, -2, ArrowAreaWidth, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        _text.TextChanged += OnTextChanged;
        _text.LostFocus += OnTextLostFocus;

        // キーボードの展開操作（Alt+↓ / F4）でも同じ一覧を出す（標準の一覧は開かない）
        _text.KeyDown += OnTextKeyDown;

        // 枠と展開ボタンは標準のコンボボックスが担う（自前の枠・▼・… を作らない）。
        // 標準の一覧は使わないため項目は持たせず、**展開ボタン（右端）の押下を自前で受けて標準の開閉を止める**
        // （開いてから閉じる方式は開閉が往復して一覧が出ない。 AvaloniaUI 版の と同じ）。
        // キーボードの操作は文字入力が受けるため、コンボボックス自身はフォーカスを取らない
        // （取ると Space / ↓ で標準の空の一覧が開く）。
        _combo = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            ChangeOnWheel = false,
        };
        _combo.Focusable(false);
        _combo.IsHitTestVisible = false;

        // 標準のコンボボックスは項目を持たないため、右端だけに透明な操作領域を重ねる。
        // コンボボックス自身へ MouseDown を寄せる方式は、テキスト入力との重なりで
        // 実クリックのときに届かないことがあるため、操作領域を最上位へ置く。
        _toggleArea = new Border
        {
            Width = ToggleAreaWidth,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Stretch,
            Background = MewColor.Transparent,
        };

        // 入力欄は 1 つの行に見せる（枠はコンボボックス、文字はその内側へ重ねたテキスト入力）。
        // 現在色の四角は**最後に重ねる**（コンボボックスとテキスト入力より手前に描く）。
        // 文字は四角の分だけ右から始める（テキスト入力の左の余白で空ける）
        _swatch = new Border
        {
            Width = CurrentColorSwatchSize,
            Height = CurrentColorSwatchSize,
            CornerRadius = 2,
            BorderThickness = 1,
            BorderBrush = MewColor.FromArgb(0x66, 0x80, 0x80, 0x80),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(CurrentColorSwatchMargin, 0, 0, 0),
            IsHitTestVisible = false,
        };
        var row = new Grid();
        row.Add(_combo);
        row.Add(_text);
        row.Add(_swatch);
        row.Add(_toggleArea);
        Add(row);

        // カラーピッカーは**自身のドロップダウン**を使う（内容を自前のポップアップへ入れると
        // 折り畳んだ見出ししか表示されない。 ColorPicker はドロップダウン コントロールである）。
        // アンカーは 1×1 にして右下へ寄せ、折り畳んだ見出しを描かないよう切り取る。
        // **有効にしたまま 1×1 に切り取る**: `IsHitTestVisible = false` にすると、
        // この要素を親として開くドロップダウン（ピッカー本体）まで入力を受け取れなくなり、
        // **ピッカーを表示しても操作できません**。 1×1 の右下なので、
        // 行の操作を妨げることもありません。
        _picker = new ColorPicker
        {
            Kind = ColorPickerKind.Both,
            ShowAlpha = true,
            SelectedColor = MewColor.FromArgb(0xFF, 0xFF, 0xFF, 0xFF),
            Width = 1,
            Height = 1,
            BorderBrush = MewColor.FromRgb(0x68, 0x68, 0x68),
            BorderThickness = 1,
            CornerRadius = 2,
            Background = MewColor.FromRgb(0xF3, 0xF3, 0xF3),
            VerticalAlignment = VerticalAlignment.Bottom,
        };
        _picker.SelectedColorChanged += OnPickerColorChanged;

        var pickerHost = new Grid
        {
            Width = 1,
            Height = 1,
            VerticalAlignment = VerticalAlignment.Bottom,
        };
        pickerHost.ClipToBounds(true);
        pickerHost.Add(_picker);
        Add(pickerHost);

        _itemTemplate = new DelegateTemplate<ColorSelectorItem>(
            _ => CreateItemRow(ListFontSize),
            static (view, item, _, _) => ApplyItemToRow(view, item),
            static (_, _, _, _) => { });

        // 上部のタブは表示の設定と中身から作り直す（RefreshList が中身を入れ替える）。
        // 分類ごとに一覧を差し替える（テーマの色が多いため、1 つの一覧へ混ぜると色名を探しにくい）。
        // 表示中のタブへ一覧の幅を均等割りする
        _tabStrip = new Grid { Spacing = TabSpacing };
        _body = new Grid();
        _settingsButton = new ToggleButton
        {
            Padding = new Thickness(0),
            Width = SettingsButtonWidth,
            MinWidth = SettingsButtonWidth,
            Height = CategoryTabHeight,
            MinHeight = CategoryTabHeight,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        }.Content(new TextBlock
        {
            Text = "⚙",
            FontSize = CategoryTabFontSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        });
        _settingsButton.ToolTip("タブの表示と並び順");
        _settingsButton.OnCheckedChanged(OnSettingsButtonChanged);
        _listViewButton = CreateViewModeButton("リスト表示");
        _swatchViewButton = CreateViewModeButton("タイル表示");
        _listViewButton.OnCheckedChanged(_ =>
        {
            if (!_switchingViewModes)
            {
                ApplyViewMode(ColorSelectorViewMode.List);
            }
        });
        _swatchViewButton.OnCheckedChanged(_ =>
        {
            if (!_switchingViewModes)
            {
                ApplyViewMode(ColorSelectorViewMode.SwatchGrid);
            }
        });
        // 切替ボタンは 2 等分した区画の中央へ置く（WinUI 3 版と同じ。 横幅いっぱいへ引き伸ばさない）
        _viewModeSegment = new Grid { Spacing = 2 };
        _viewModeSegment.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        _viewModeSegment.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        _viewModeSegment.Add(_listViewButton);
        _viewModeSegment.Add(_swatchViewButton);
        Grid.SetColumn(_listViewButton, 0);
        Grid.SetColumn(_swatchViewButton, 1);
        _viewModeSegment.IsVisible(false);

        // 一覧の幅は**行の内容に合わせる**（既定のまま置くと、ポップアップが使える領域の幅いっぱいへ広がる）。
        // 左寄せにすると希望サイズが内容の実寸になり、文字サイズや行の文言が変われば幅も追随する
        _listPanel = new StackPanel().Vertical().Spacing(6).Children(_tabStrip, _viewModeSegment, _body, _settingsPanel);
        _listPanel.Margin = new Thickness(PopupSidePadding, PopupEdgePadding, PopupSidePadding, PopupEdgePadding);

        // 一覧の下地を塗る（透明のままだと、代表色パレットの ■ の間から背後の画面が透ける）。
        // 地色・枠線・角の丸みは**コンボボックス（のドロップダウン）と同じ**値を開くたびに与える
        _popupFrame = new Border { Child = _listPanel };
        _listPopup.Content = _popupFrame;
        ClipToBounds = false;

        RefreshList();
        ApplyColor(_selectedColor, raiseChanged: false);
    }

    /// <summary>一覧に並べる行の文字サイズ（DIP）を取得する。</summary>
    /// <value>テーマの文字サイズ。 テーマを解決できない場合（<c>Application.Run</c> 前）は <see cref="FallbackFontSize"/>。</value>
    /// <remarks>
    /// <b>行の実測と表示で同じ値を読む</b>: 行を画面へ付ける前に測ると、既定の文字サイズで測って実際の行と<br/>
    /// 大きさが食い違う。 測る側（<see cref="MeasureListContentWidth"/>）と作る側（<see cref="CreateItemRow"/>）が<br/>
    /// 同じ値を読むことで、必要な幅と実際の行が一致する。
    /// </remarks>
    private static double ListFontSize
        => Application.IsRunning ? Application.Current.Theme.Metrics.FontSize : FallbackFontSize;

    /// <summary>選択中の色（保存値）を取得または設定する。</summary>
    /// <value><c>#AARRGGBB</c>（アルファが先頭）の保存値。 色名や <c>+{n}%</c> の入力も設定できる（正規化する）。</value>
    /// <remarks>
    /// <b>テーマの色は読むたびに解決する</b>: 識別子を持つ間は、そのときのテーマの色を返す
    /// （テーマが変わっても値が古いままにならない。実測）。
    /// </remarks>
    public string SelectedColor
    {
        get => _selectedThemeColor is { } key && TryResolveThemeColor(key, out var hex)
            ? hex
            : _selectedColor;
        set => ApplyColor(value, raiseChanged: true);
    }

    /// <summary>一覧の並び順を取得または設定する。</summary>
    /// <value>色名順（<see cref="ColorSortMode.ByName"/>）または色相順（<see cref="ColorSortMode.ByHue"/>）。 既定は色相順。</value>
    public ColorSortMode ColorSortMode
    {
        get => _colorSortMode;
        set
        {
            if (_colorSortMode == value)
            {
                return;
            }

            _colorSortMode = value;
            RefreshList();
        }
    }

    /// <summary>一覧の先頭に UI のテーマの色を並べるかどうかを取得または設定する。</summary>
    /// <value>並べる場合は true（既定）。</value>
    /// <remarks>
    /// <b>値は UI のテーマから取る</b>: テーマの色は UI ごとに異なるため、コアの色名の表には含めない<br/>
    /// （一覧を作るたびに解決するため、明暗の切替とアクセント色の変更に追随する）。<br/>
    /// <b>並べない場合はコアの色名だけ</b>になる（一覧は次に開くときに作り直す）。
    /// </remarks>
    public bool ShowThemeColors { get; set; } = true;

    /// <summary>一覧のカスタム タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>中身（<see cref="CustomTabs"/>）が空のときは表示しない（タブだけが出て一覧が空になるのを防ぐ）。</remarks>
    public bool ShowCustomTabs { get; set; } = true;

    /// <summary>一覧の「代表色」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    public bool ShowRepresentativeTab { get; set; } = true;

    /// <summary>代表色タブの表示モードを取得または設定する。</summary>
    /// <value>リスト表示またはタイル表示（既定はタイル表示）。</value>
    public ColorSelectorViewMode RepresentativeViewMode
    {
        get => _representativeViewMode;
        set
        {
            if (_representativeViewMode == value)
            {
                return;
            }

            _representativeViewMode = value;
            RefreshOpenList();
        }
    }

    /// <summary>色名タブの表示モードを取得または設定する。</summary>
    /// <value>リスト表示またはタイル表示（既定はリスト表示）。</value>
    public ColorSelectorViewMode NamedViewMode
    {
        get => _namedViewMode;
        set
        {
            if (_namedViewMode == value)
            {
                return;
            }

            _namedViewMode = value;
            RefreshOpenList();
        }
    }

    /// <summary>一覧の「Picker」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>
    /// <b>MewUI のカラーピッカーはインライン表示できない</b>: <see cref="ColorPicker"/> 自身がドロップダウンであり、
    /// 中身をポップアップへ埋め込む API を持たない。 そのためタブを選ぶとタブ付きの一覧を閉じてから<br/>
    /// ピッカーのドロップダウンを開く（2 つのドロップダウンを重ねない）。
    /// </remarks>
    public bool ShowPickerTab { get; set; } = true;

    /// <summary>一覧の「テーマカラー」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>テーマの色を使わないアプリでは隠せる（タブが 1 つになれば題名も隠せる）。</remarks>
    public bool ShowThemeColorTab { get; set; } = true;

    /// <summary>一覧の「色名」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    public bool ShowNamedColorTab { get; set; } = true;

    /// <summary>一覧のタブの題名を表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>
    /// <b>タブが 1 つだけのときに効く</b>: 切り替える相手が無いため、題名を省いて一覧を狭くできる。<br/>
    /// タブが 2 つ以上あるときは切り替えに必要なので、本値に関わらず表示する。
    /// </remarks>
    public bool ShowTabTitles { get; set; } = true;

    /// <summary>一覧へ追加する「カスタム」タブを取得または設定する。</summary>
    /// <value>追加するタブ。 空（既定）の場合は追加しない。</value>
    /// <remarks>
    /// <b>代表色をすぐ選べるようにする</b>: 用途ごとのタブ（例: 枠線の色）を足せる。 空のタブは表示しない。<br/>
    /// 一覧は開くたびに作るため、設定を差し替えたあとの一覧から反映される。<br/>
    /// 並べ方は <see cref="ColorSelectorCustomTab.Columns"/> で選ぶ（0 は色名付きの一覧 / 1 以上は ■ の格子）。
    /// </remarks>
    public IReadOnlyList<ColorSelectorCustomTab> CustomTabs { get; set; } = [];

    /// <summary>一覧のタブのうち API が指定する基準の並び順を取得または設定する。</summary>
    /// <value>タブの識別子（<see cref="ColorSelectorTabKeys"/>。 カスタム タブは <see cref="ColorSelectorTabKeys.Custom"/>）の並び。 空（既定）の場合は既定の並び順。</value>
    /// <remarks>
    /// <b>API が指定するのは基準の並び順である</b>: 指定しなかったタブは既定の順序のまま末尾へ置く。
    /// 利用者が設定タブで並べ替えた共有設定（同じ <c>Tag</c>）がある場合は、利用者の並びを優先する。
    /// 表示・非表示は変えない（<see cref="ShowRepresentativeTab"/> などが決める）。
    /// </remarks>
    public IReadOnlyList<string> TabOrder
    {
        get => _tabOrder;
        set
        {
            var next = value ?? [];
            if (_tabOrder.SequenceEqual(next, StringComparer.Ordinal))
            {
                return;
            }

            _tabOrder = [.. next];
            RefreshOpenList();
        }
    }

    /// <summary>一覧のタブの行の右端に設定タブ（歯車ボタン）を表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>false の場合は歯車ボタンを出さず、利用者は設定タブを開けない（タブの幅の計算からも歯車ボタンの幅を除く）。</remarks>
    public bool ShowSettingsTab
    {
        get => _showSettingsTab;
        set
        {
            if (_showSettingsTab == value)
            {
                return;
            }

            _showSettingsTab = value;
            if (!value)
            {
                _settingsOpen = false;
                _settingsPanel.IsVisible(false);
            }

            RefreshOpenList();
        }
    }

    /// <summary>設定タブで行のドラッグによる並べ替えを許可するかどうかを取得または設定する。</summary>
    /// <value>許可する場合は true（既定）。</value>
    /// <remarks>false の場合は並べ替えのつまみ（≡）を出さず、チェック ボックスによる表示・非表示の切り替えだけを使えるようにする。</remarks>
    public bool AllowTabReorder
    {
        get => _allowTabReorder;
        set
        {
            if (_allowTabReorder == value)
            {
                return;
            }

            _allowTabReorder = value;
            RefreshOpenList();
        }
    }

    /// <summary>選択中のテーマの色の識別子を取得または設定する（例: <c>背景</c>）。</summary>
    /// <value>テーマの色を選んでいるときの識別子。 色名・カラーコードを選んでいるときは null。</value>
    /// <remarks>
    /// <b>テーマの色は名前で覚える</b>: 選んだ時点の色（<c>#AARRGGBB</c>）を保存すると、明暗の切替やアクセント色の変更へ<br/>
    /// 追随できない。 本プロパティが識別子を持つ間は <see cref="SelectedColor"/> を<b>そのときのテーマの色</b>へ<br/>
    /// 解決し直す（テーマが変わると <see cref="SelectedColor"/> も変わり、変更イベントが届く）。
    /// </remarks>
    public string? SelectedThemeColor
    {
        get => _selectedThemeColor;
        set
        {
            if (string.Equals(_selectedThemeColor, value, StringComparison.Ordinal))
            {
                return;
            }

            _selectedThemeColor = value;
            if (value is not null && TryResolveThemeColor(value, out var hex))
            {
                ApplyThemeColor(hex);
            }
            else
            {
                ApplyColor(_selectedColor, raiseChanged: false);
            }
        }
    }

    /// <summary>テキスト部の表記を取得または設定する。</summary>
    /// <value>色名 + 不透明度（既定）またはカラーコード。 入力欄は編集できるため、表記と異なる形の入力も受理する。</value>
    public ColorTextFormat TextFormat
    {
        get => _textFormat;
        set
        {
            if (_textFormat == value)
            {
                return;
            }

            _textFormat = value;
            ApplyColor(_selectedColor, raiseChanged: false);
        }
    }

    /// <summary>入力欄の文字サイズ（DIP）を取得または設定する。</summary>
    /// <value>文字サイズ。 <see cref="double.NaN"/>（既定）の場合はテーマの既定（<c>ThemeMetrics.FontSize</c>）を使う。</value>
    /// <remarks>
    /// <b>MewUI の文字サイズは継承されない</b>: 他の UI（Avalonia / WinUI 3）は親の <c>FontSize</c> を継承するため
    /// 周囲の入力欄と同じ大きさになるが、MewUI の要素は自分の値だけを使う。 設定画面のように周囲の入力欄より
    /// 小さい文字で表示されるのを避けるため、ホストが同じ値を設定できるようにする。
    /// </remarks>
    public double TextFontSize
    {
        get => _text.FontSize;
        set
        {
            _text.FontSize(value);
            _combo.FontSize(value);
        }
    }

    /// <summary>入力が無効なときに枠線を赤くするかを取得または設定する。</summary>
    /// <value>true の場合は <see cref="HasValidationError"/> が true の間、入力欄（コンボボックス）の枠線を赤にする。 既定は false。</value>
    public bool HighlightBorderOnError
    {
        get => _highlightBorderOnError;
        set
        {
            _highlightBorderOnError = value;
            UpdateBorderValidationVisual();
        }
    }

    /// <summary>バリデーション エラーがあるかを取得する。</summary>
    /// <value>現在の入力が無効な場合 true。</value>
    public bool HasValidationError { get; private set; }

    /// <summary>バリデーション エラーのメッセージを取得する。</summary>
    /// <value>無効な場合の理由。 有効な場合は null。</value>
    public string? ValidationErrorMessage { get; private set; }

    /// <summary>内部ロガーを取得または設定する。</summary>
    /// <value>ロガー。 null を設定した場合は <see cref="NullLogger"/> を使う。</value>
    public ILogger Logger
    {
        get => _log;
        set => _log = value ?? NullLogger.Instance;
    }

    /// <summary>ログの接頭辞を取得または設定する。</summary>
    /// <value>接頭辞。 null の場合は既定値（<c>[ColorSelector]</c>）を使う。</value>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
            ColorSelectorLogMessage.Prefix = value ?? ColorSelectorLogMessage.DefaultPrefix;
        }
    }

    /// <summary>入力欄を兼ねるコンボボックスを取得する（テストからの検証用）。</summary>
    /// <value>枠と展開ボタンを描く標準のコンボボックス。</value>
    internal ComboBox Combo => _combo;

    /// <summary>文字の入力と表示を担うテキスト入力を取得する（テストからの検証用）。</summary>
    /// <value>コンボボックスの文字の位置へ重ねたテキスト入力。</value>
    internal TextBox TextEditor => _text;

    /// <summary>入力欄の左に出す現在色の四角を取得する（テストからの検証用）。</summary>
    /// <value>「■ + 色名」に見せるための四角。</value>
    internal Border CurrentColorSwatch => _swatch;

    /// <summary>一覧のタブの行を取得する（テストからの検証用）。</summary>
    /// <value>タブ（<see cref="ToggleButton"/>）を題名の実寸へ合う列へ並べた行。</value>
    internal Grid TabStrip => _tabStrip;

    /// <summary>表示中のタブの中身を入れた入れ物を取得する（テストからの検証用）。</summary>
    /// <value>タブごとの要素を重ね、1 つだけ表示する入れ物。</value>
    internal Grid TabBody => _body;

    /// <summary>設定タブの中身の入れ物を取得する（テストからの検証用）。</summary>
    /// <value>設定タブを表示する間だけ見える入れ物。</value>
    internal Grid SettingsPanel => _settingsPanel;

    /// <summary>利用者のタブ設定を取得する（テストからの検証用）。</summary>
    /// <value>表示・非表示と並び順の設定。</value>
    internal ColorSelectorTabSettings TabSettings => _tabSettings;

    /// <summary>現在の一覧のタブを取得する（テストからの検証用）。</summary>
    /// <value><see cref="RefreshList"/> が作ったタブ（<see cref="CreateTabs"/> と同じ並び）。</value>
    internal IReadOnlyList<ColorSelectorTabSpec> Tabs => _tabs;

    /// <summary>一覧のポップアップが開いているかを取得する（テストからの検証用）。</summary>
    /// <value>開いている場合 true。</value>
    internal bool IsListOpen => _listPopup.IsOpen;

    /// <summary>一覧のタブの行が見えているかを取得する（テストからの検証用）。</summary>
    /// <value>タブが 2 つ以上、または <see cref="ShowTabTitles"/> が true の場合 true。</value>
    internal bool IsTabStripVisible => _tabStrip.IsVisible;

    /// <summary>テキスト入力が変わったときに色を反映する。</summary>
    /// <param name="text">入力された文字列。</param>
    private void OnTextChanged(string text)
    {
        if (_applying)
        {
            return;
        }

        // 直接の入力はテーマの色の選択を解く
        _selectedThemeColor = null;
        ApplyColor(text, raiseChanged: true);
    }

    /// <summary>テキスト入力からフォーカスが外れたとき、無効な入力を最後の有効値へ戻す。</summary>
    private void OnTextLostFocus()
    {
        var valid = ColorValidation.IsValid(_text.Text, ResolveCustomNameValue);
        _log.LogLostFocus(_selectedColor, valid);
        if (!ColorValidation.ShouldRecover(valid, hasLastValid: true))
        {
            return;
        }

        ApplyColor(_selectedColor, raiseChanged: false);
    }

    /// <summary>色を設定し、入力欄とツールチップへ反映する。</summary>
    /// <param name="value">設定する色（保存値・色名・<c>+{n}%</c> のいずれか）。</param>
    /// <param name="raiseChanged">変更イベントを発火する場合は true。</param>
    private void ApplyColor(string? value, bool raiseChanged)
    {
        // **利用者が付けた色名も入力として受け付ける**: 入力欄にはその名前（例: 「黒」）が出るため、
        // 貼り付けたときに無効と表示されるのは矛盾する。 解決の規則は
        // コア（ColorString.TryParseWithAliases）が単一所有する。
        var normalized = ColorString.ToArgbHex(value, ResolveCustomNameValue);
        var isValid = ColorValidation.IsValid(value, ResolveCustomNameValue);
        var state = ColorValidation.Determine(value, isValid);

        _applying = true;
        try
        {
            // テーマの色を選んでいる間は識別子を出す（色を写すと、テーマに追随していることが分からない）
            _text.Text = _selectedThemeColor is { } key
                ? ColorSelectorThemeColors.LabelPrefix + key
                : FormatDisplayText(normalized);

            // 入力欄の左の四角は入力のたびに追随させる（文字を打っている間も現在の色が分かる）
            UpdateCurrentColorSwatch(normalized);

            // 入力欄のツールチップは「カラーコード （表示色名+n%）」を出す
            UpdateColorToolTip(normalized);

            HasValidationError = state.HasError;
            ValidationErrorMessage = state.Message;
            UpdateBorderValidationVisual();
        }
        finally
        {
            _applying = false;
        }

        // ピッカーの操作中は変更のたびに記録しない（閉じたときに 1 回だけ記録する）
        if (!_suppressColorLog)
        {
            _log.LogSettingChanged(nameof(SelectedColor), _selectedColor, normalized);
        }

        // **無効な入力は保存値にしない**: 最後の有効値を残す（保存値まで無効な文字列にすると、
        // フォーカスを外したときに戻す先が無くなる。実測）。
        if (!isValid)
        {
            return;
        }

        var changed = !string.Equals(_selectedColor, normalized, StringComparison.Ordinal);
        _selectedColor = normalized;

        // 一覧の選択状態も現在の色（不透明度を含むカラーコード）へ合わせる
        UpdateSelectionInViews();
        if (changed && raiseChanged)
        {
            SelectedColorChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>入力欄の左の四角を現在色で塗る（「■ + 色名」に見せる）。</summary>
    /// <param name="color">表示する色（保存値）。</param>
    /// <remarks>無効な入力の間は四角を隠す（前の色を出すと、その色が選ばれていると誤解される）。</remarks>
    private void UpdateCurrentColorSwatch(string? color)
    {
        if (ColorString.TryParse(color, out var parsed, out _))
        {
            _swatch.Background = ToMewColor(parsed);
            _swatch.IsVisible = true;
            return;
        }

        _swatch.IsVisible = false;
    }

    /// <summary>入力欄のツールチップを現在の色へ合わせる。</summary>
    /// <param name="color">表示する色（保存値）、または正規化前の値。</param>
    private void UpdateColorToolTip(string? color)
    {
        var normalized = ColorString.ToArgbHex(color);
        var tooltip = ColorSelectorPresenter.FormatColorToolTip(normalized, CreateAvailableTabs());
        _text.ToolTip(tooltip);
        _combo.ToolTip(tooltip);
    }

    /// <summary>入力欄へ出す文字列を決める（カスタム タブの色名を優先する）。</summary>
    /// <param name="normalized">保存値（<c>#AARRGGBB</c>）。</param>
    /// <returns>表示する文字列。</returns>
    /// <remarks>
    /// 不透明度があるときは色名へ <c>+{n}%</c> を足す（色名だけでは不透明度が伝わらない）。<br/>
    /// 保存値はアルファ先頭の 16 進であり <c>+{n}%</c> を含まないため、不透明度はアルファから求める
    /// （<see cref="ColorString.ToDisplayText"/> と同じ解釈）。
    /// </remarks>
    private string FormatDisplayText(string normalized)
        => ColorSelectorPresenter.FormatDisplayText(normalized, _textFormat, CustomTabs);

    /// <summary>利用者が付けた色名（カスタム タブの名前）を保存値へ解決する。</summary>
    /// <param name="text">入力された色名。</param>
    /// <returns>解決した保存値。 見つからない場合は <see langword="null"/>。</returns>
    private string? ResolveCustomNameValue(string? text)
        => ColorSelectorPresenter.ResolveCustomNameValue(text, CustomTabs);

    /// <summary>テーマが変わったときに、テーマの色を選んでいる間はその色を解決し直す。</summary>
    /// <param name="oldTheme">変更前のテーマ。</param>
    /// <param name="newTheme">変更後のテーマ。</param>
    protected override void OnThemeChanged(Theme oldTheme, Theme newTheme)
    {
        base.OnThemeChanged(oldTheme, newTheme);
        ReapplyThemeColor();
    }

    /// <summary>テーマの色の識別子から、そのときのテーマの色を解決する。</summary>
    /// <param name="key">識別子（例: <c>背景</c>）。</param>
    /// <param name="hex">解決した色（<c>#AARRGGBB</c>）。</param>
    /// <returns>解決できた場合は true（その UI に無い色は false）。</returns>
    /// <remarks>一覧を作る処理と同じ解決を使う（別の表を持つと一覧の表示と解決した色が食い違う）。</remarks>
    public bool TryResolveThemeColor(string key, out string hex)
    {
        foreach (var item in CreateItems())
        {
            if (string.Equals(item.ThemeKey, key, StringComparison.Ordinal))
            {
                hex = item.Value;
                return true;
            }
        }

        hex = string.Empty;
        return false;
    }

    /// <summary>テーマの色を選んでいる間、そのときのテーマの色へ解決し直す。</summary>
    private void ReapplyThemeColor()
    {
        if (_selectedThemeColor is { } key && TryResolveThemeColor(key, out var hex))
        {
            ApplyThemeColor(hex);
        }
        else
        {
            ApplyColor(_selectedColor, raiseChanged: false);
        }
    }

    /// <summary>解決したテーマの色を <see cref="SelectedColor"/> へ書く（識別子は消さない）。</summary>
    /// <param name="hex">解決した色（<c>#AARRGGBB</c>）。</param>
    private void ApplyThemeColor(string hex)
    {
        _applying = true;
        try
        {
            _selectedColor = hex;
        }
        finally
        {
            _applying = false;
        }

        ApplyColor(hex, raiseChanged: true);
    }

    /// <summary>検証エラーの強調を入力欄の枠線へ反映する。</summary>
    /// <remarks>
    /// <b>枠は標準のコンボボックスが持つ</b>: 自前の枠を持たないため、コンボボックスの枠線の色を変える<br/>
    /// （エラーでないときは自分の値を消し、テーマの枠線の色へ戻す）。
    /// </remarks>
    private void UpdateBorderValidationVisual()
    {
        if (_highlightBorderOnError && HasValidationError)
        {
            _combo.BorderBrush(s_errorColor);
        }
        else
        {
            _combo.ClearLocalValue(Control.BorderBrushProperty);
        }
    }

    // ====================================================================
    // 一覧（タブ付きのポップアップ）
    // ====================================================================

    /// <summary>透明な展開操作領域（右端）が押されたときに、タブ付きのポップアップを出す。</summary>
    /// <param name="e">マウスのイベント引数。</param>
    /// <remarks>
    /// <b>標準の一覧を開かせない</b>: コンボボックスは入力を処理する前に <c>MouseDown</c> を通知するため、<br/>
    /// ここで <see cref="MouseEventArgs.Handled"/> を立てると標準の開閉が行われない（開いてから閉じる方式は
    /// 開閉が往復して一覧が出ない。 AvaloniaUI 版の）。<br/>
    /// <b>右端の展開ボタンの範囲だけを自前で扱う</b>: 文字を扱う左側は標準の入力のまま残す。<br/>
    /// <b>表示は入力の処理の後へ回す</b>: 押下の処理中に開くと、同じ押下で閉じ直されることがある。
    /// </remarks>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButton.Left)
        {
            return;
        }

        var point = e.GetPosition(this);
        if (point.X < Bounds.Width - ToggleAreaWidth)
        {
            return;
        }

        e.Handled = true;

        // 自分の展開ボタンの押下は「外側の押下」として扱わない（閉じてすぐ開き直さない）
        _suppressOwnerDismiss = true;
        ToggleList();
    }

    /// <summary>キーボードの展開操作（Alt+↓ / F4）でタブ付きのポップアップを出す。</summary>
    /// <param name="e">キーのイベント引数。</param>
    /// <remarks>標準の一覧は開かせない（<see cref="OnMouseDown"/> と同じ一覧を出す）。</remarks>
    private void OnTextKeyDown(KeyEventArgs e)
    {
        var altDown = e.Key == Key.Down && e.AltKey;
        if (!altDown && e.Key != Key.F4)
        {
            return;
        }

        e.Handled = true;
        ShowList();
    }

    /// <summary>タブ付きの一覧のポップアップを開閉する。</summary>
    /// <remarks>
    /// <b>表示できるタブが 1 つも無ければ開かない</b>（空の一覧を見せない）。<br/>
    /// テストから開閉を検証できるよう公開する（開けない場合は何もしないため、アプリ実行前でも安全である）。
    /// </remarks>
    internal void ToggleList()
    {
        if (IsListOpen)
        {
            HideList();
            return;
        }

        ShowList();
    }
    /// <summary>タブ付きの一覧を表示する（開くたびに作り直す）。</summary>
    /// <remarks>
    /// <b>開くたびに作り直す</b>: テーマの色は <c>Application.Run</c> 後にしか解決できず、明暗やアクセント色の
    /// 変更にも追随させる必要があるため、構築時に作った一覧をそのまま使わない。<br/>
    /// <b>タブの中身は選んだものだけを作る</b>: 開いていないタブ（カラーピッカーなど）の内容を作らない。<br/>
    /// <b>MewUI のポップアップを使う</b>: 外側の押下とフォーカスの移動で閉じ、影も枠も標準の
    /// ポップアップとして描かれる（自前のウィンドウではフォーカスの移動を検出できなかった）。
    /// </remarks>
    private void ShowList()
    {
        RefreshList();
        if (_tabs.Count == 0)
        {
            return;
        }

        if (_tabs.Count == 1 && _tabs[0].IsPicker)
        {
            HideList();
            OpenPickerDeferred();
            return;
        }

        ApplyListPopupFrame();

        // 前回のタブで確定した大きさが残っていると、より小さいタブが切れるため戻す
        _listPanel.Width = double.NaN;
        _listPanel.Height = double.NaN;

        ShowListPopup();

        _log.LogOpenList(_selectedColor);
    }

    /// <summary>一覧の枠（地色・枠線・角の丸み）をコンボボックスと同じ値にする。</summary>
    /// <remarks>
    /// <b>標準の値を使う</b>: 地色と枠線はテーマのパレット、太さと角の丸みはテーマの寸法
    /// （<c>ControlBorderThickness</c> / <c>ControlCornerRadius</c>）から取る。
    /// 入力欄と同じ見た目にするため、独自の色や太さを置かない。
    /// </remarks>
    private void ApplyListPopupFrame()
    {
        if (!Application.IsRunning)
        {
            return;
        }

        var palette = Application.Current.Theme.Palette;
        var metrics = Application.Current.Theme.Metrics;
        _popupFrame.Background = palette.ControlBackground;
        _popupFrame.BorderBrush = palette.ControlBorder;
        _popupFrame.BorderThickness = metrics.ControlBorderThickness;
        _popupFrame.CornerRadius = metrics.ControlCornerRadius;
    }

    /// <summary>一覧のポップアップをコンボボックスの直下へ開く。</summary>
    private void ShowListPopup()
    {
        if (_listPopup.IsOpen)
        {
            // 開いたまま中身が変わったときは、位置と大きさだけ測り直す
            _listPopup.PlacementTarget = _combo;
            _listPopup.PlacementRect = null;
            _listPopup.Placement = PopupAnchorSide.Below;
            return;
        }

        _listPopup.PlacementTarget = _combo;
        _listPopup.PlacementRect = null;
        _listPopup.Placement = PopupAnchorSide.Below;
        _listPopup.IsOpen = true;
        ObserveOwnerForDismiss();
    }

    /// <summary>一覧を閉じる条件（所有ウィンドウの外側の押下・非アクティブ化）を登録する。</summary>
    /// <remarks>
    /// <b>ポップアップ内の操作で閉じない</b>: ポップアップは別ウィンドウなので、内側の操作では
    /// 所有ウィンドウの <c>MouseDown</c> が届かない。 外側の押下と、ウィンドウが非アクティブになったときだけ閉じる。
    /// </remarks>
    private void ObserveOwnerForDismiss()
    {
        if (FindVisualRoot() is not Window owner || ReferenceEquals(_dismissOwner, owner))
        {
            return;
        }

        ReleaseOwnerDismiss();
        _dismissOwner = owner;
        owner.MouseDown += OnOwnerMouseDown;
        owner.Deactivated += OnOwnerDeactivated;
    }

    /// <summary>閉じる条件の登録を解除する。</summary>
    private void ReleaseOwnerDismiss()
    {
        if (_dismissOwner is not { } owner)
        {
            return;
        }

        owner.MouseDown -= OnOwnerMouseDown;
        owner.Deactivated -= OnOwnerDeactivated;
        _dismissOwner = null;
    }

    /// <summary>所有ウィンドウの外側を押したら一覧を閉じる。</summary>
    private void OnOwnerMouseDown(MouseEventArgs e)
    {
        if (_suppressOwnerDismiss)
        {
            // 自分の展開ボタンの押下（閉じるか開くかは ToggleList が決める）
            _suppressOwnerDismiss = false;
            return;
        }

        if (_listPopup.IsOpen)
        {
            HideList();
        }
    }

    /// <summary>所有ウィンドウが非アクティブになったら一覧を閉じる（別のアプリへ移ったとき）。</summary>
    private void OnOwnerDeactivated()
    {
        if (_listPopup.IsOpen)
        {
            HideList();
        }
    }

    /// <summary>一覧を閉じる。</summary>
    private void HideList()
    {
        ReleaseOwnerDismiss();
        _settingsOpen = false;
        _settingsPanel.IsVisible(false);
        if (_listPopup.IsOpen)
        {
            _listPopup.Close();
        }
    }

    /// <summary>表示モードを切り替える（代表・色名・カスタム タブが対象）。</summary>
    /// <param name="mode">リストまたは色の四角の格子。</param>
    /// <remarks>
    /// <b>タブ定義の列数も書き換える</b>: 中身はタブ定義の列数から作るため、表示モードだけを変えると
    /// 切替が反映されない（タイル表示のまま残る）。
    /// </remarks>
    internal void ApplyViewMode(ColorSelectorViewMode mode)
    {
        var index = _tabs.FindIndex(tab => string.Equals(tab.Key, _listTabKey, StringComparison.Ordinal));
        if (index < 0 || index >= _tabSlots.Count)
        {
            return;
        }

        var tab = _tabs[index];
        var isGrid = mode == ColorSelectorViewMode.SwatchGrid;
        if (string.Equals(tab.Key, "representative", StringComparison.Ordinal))
        {
            _representativeViewMode = mode;
        }
        else if (string.Equals(tab.Key, "named", StringComparison.Ordinal))
        {
            _namedViewMode = mode;
        }
        else if (!tab.Key.StartsWith("custom:", StringComparison.Ordinal))
        {
            return;
        }

        _tabs[index] = ColorSelectorPresenter.ResolveTabForViewMode(tab, mode);
        _switchingViewModes = true;
        try
        {
            _listViewButton.IsChecked(!isGrid);
            _swatchViewButton.IsChecked(isGrid);
        }
        finally
        {
            _switchingViewModes = false;
        }

        _tabSlots[index].Clear();
        _tabSlots[index].Add(CreateTabView(_tabs[index], _listWidth, index));

        RefreshOpenListLayout();
    }

    /// <summary>開いている一覧の中身の大きさが変わったときに、ポップアップの大きさを測り直す。</summary>
    /// <remarks>
    /// <b>測り直さないと下が切れる</b>: ポップアップは開いたときの大きさのままなので、より高いタブへ
    /// 切り替えると下端が切れ、より低いタブへ切り替えると余白が残る（実測）。<br/>
    /// <b>閉じて開き直さない</b>: 押下の処理の途中で閉じると一覧ごと消える（実測）。 開いたまま
    /// <see cref="Popup.PlacementTarget"/> とターゲットの実寸で測り直す。
    /// </remarks>
    private void RefreshOpenListLayout()
    {
        if (!_listPopup.IsOpen)
        {
            return;
        }

        // 前のタブで確定した大きさを戻してから測り直す（残っていると中身の実寸が使われない）
        _listPanel.Width = double.NaN;
        _listPanel.Height = double.NaN;
        _tabStrip.InvalidateMeasure();
        _body.InvalidateMeasure();
        _listPanel.InvalidateMeasure();
        _popupFrame.InvalidateMeasure();
        _listPopup.PlacementTarget = _combo;
        _listPopup.PlacementRect = null;
        _listPopup.Placement = PopupAnchorSide.Below;
    }

    /// <summary>開いている一覧の表示モードを変えたときに、中身だけを作り直す。</summary>
    private void RefreshOpenList()
    {
        if (!IsListOpen)
        {
            return;
        }

        RefreshList();
    }

    /// <inheritdoc/>
    protected override void OnMewPropertyChanged(MewProperty property)
    {
        base.OnMewPropertyChanged(property);
        if (property == FrameworkElement.TagProperty)
        {
            EnsureTabSettingsSubscription();
            RefreshOpenList();
        }
    }

    /// <summary><c>Tag</c> に合わせて共有設定の購読を張り直す。</summary>
    /// <remarks>
    /// <b><c>Tag</c> が <see langword="null"/> の場合は共有しない</b>: インスタンス固有の設定（<c>_localTabSettings</c>）を使う。<br/>
    /// <b>購読は購読者を弱参照で保持する</b>: コントロールの破棄を妨げない。
    /// </remarks>
    private void EnsureTabSettingsSubscription()
    {
        var tag = Tag;
        if (Equals(_subscribedTabTag, tag))
        {
            return;
        }

        _tabSettingsSubscription?.Dispose();
        _tabSettingsSubscription = null;
        _subscribedTabTag = tag;
        if (tag is not null)
        {
            _tabSettingsSubscription = ColorSelectorTabSettingsStore.Subscribe(
                tag,
                this,
                static (owner, _) => ((ColorSelectorControl)owner).OnSharedTabSettingsChanged());
        }
    }

    /// <summary>同じ <c>Tag</c> の別のコントロールが共有設定を変えたときに一覧を作り直す。</summary>
    private void OnSharedTabSettingsChanged()
    {
        if (_changingOwnTabSettings)
        {
            return;
        }

        if (Application.IsRunning && Application.Current is { } app && app.Dispatcher is { } dispatcher)
        {
            dispatcher.BeginInvoke(RefreshOpenList);
            return;
        }

        RefreshOpenList();
    }

    /// <summary>共有する生のタブ設定（<c>Tag</c> があれば共有ストア、無ければインスタンス固有）を取得する。</summary>
    private ColorSelectorTabSettings RawTabSettings
        => Tag is { } tag ? ColorSelectorTabSettingsStore.Get(tag) : _localTabSettings;

    /// <summary>共有する生のタブ設定を書き込む。</summary>
    /// <param name="settings">書き込む設定。</param>
    private void SetRawTabSettings(ColorSelectorTabSettings settings)
    {
        if (Tag is { } tag)
        {
            ColorSelectorTabSettingsStore.Set(tag, settings);
        }
        else
        {
            _localTabSettings = settings;
        }
    }

    /// <summary>利用可能なタブ・API の基準の並び・共有設定から、このコントロールの実効設定を求める。</summary>
    /// <param name="availableTabs">利用可能なタブ。</param>
    /// <returns>正規化した実効設定。</returns>
    private ColorSelectorTabSettings ResolveTabSettings(IReadOnlyList<ColorSelectorTabSpec> availableTabs)
    {
        EnsureTabSettingsSubscription();
        return RawTabSettings.Normalize(availableTabs, _tabOrder);
    }

    /// <summary>一覧の右端に置く歯車ボタンの幅（DIP。 歯車ボタンを出さない場合は 0）。</summary>
    private double SettingsTrailingWidth => _showSettingsTab ? SettingsButtonWidth : 0;

    /// <summary>一覧のタブと中身を作り直す。</summary>
    /// <remarks>
    /// <b>タブも作り直す</b>: タブは表示の設定（<see cref="ShowCustomTabs"/> など）と <see cref="CustomTabs"/> から<br/>
    /// 決まるため、項目と同じ機会に作り直す（空のタブを残さない）。<br/>
    /// <b>中身は選んだタブだけを作る</b>: 表示していないタブ（カラーピッカーなど）の内容を作らない
    /// （開いていないのにピッカーのログを出さない）。<br/>
    /// <b>作り直しの途中で選択が動いても利用者の選択として扱わない</b>: 扱うと、並び順を変えただけで色の変更として処理される。<br/>
    /// タブの作り直しは一覧を開くまで起きないため、テストからの検証用に公開する。
    /// </remarks>
    internal void RefreshList()
    {
        // 設定タブには非表示のタブも並べるため、利用可能なタブと表示するタブを分けて作る
        if (!_showSettingsTab)
        {
            _settingsOpen = false;
        }

        var available = CreateAvailableTabs();
        _tabSettings = ResolveTabSettings(available);
        var tabs = new List<ColorSelectorTabSpec>(_tabSettings.Apply(available, _tabOrder));
        _tabs.Clear();
        _tabs.AddRange(tabs);
        _tabButtons.Clear();
        _tabSlots.Clear();
        _selectionUpdaters.Clear();
        _tabStrip.Clear();
        _body.Clear();
        _settingsPanel.Clear();
        _settingsPanel.IsVisible(false);
        _settingsPanel.Width = double.NaN;

        // 幅は**タブと中身を作る前に決める**（タブの行・一覧の内容のうち最も広いもの。 コントロールの幅は含めない）。
        // 決めずに置くとタブの行だけが広がり、スクロール バーがポップアップの途中に出る。 コントロールの幅は含めない。
        _listWidth = ResolveFlyoutWidth(tabs);
        _body.Width = tabs.Count == 0 ? double.NaN : _listWidth;
        _settingsPanel.Width = tabs.Count == 0 ? double.NaN : _listWidth;

        // 表示中のタブへ一覧の幅を均等割りする
        ConfigureTabStrip(tabs);

        for (var i = 0; i < tabs.Count; i++)
        {
            var index = i;
            var button = CreateCategoryTab(tabs[i].Title);
            button.OnCheckedChanged(_ => OnTabChanged(index));
            _tabButtons.Add(button);
            Grid.SetColumn(button, i);
            _tabStrip.Add(button);

            // 入れ物だけを作り、中身は表示するときに作る（開いていないタブを作らない）
            var slot = new Grid();
            slot.IsVisible(false);
            _tabSlots.Add(slot);
            _body.Add(slot);
        }

        // タブの右端に設定の歯車ボタンを置く（列は ConfigureTabStrip が加えている）
        if (tabs.Count > 0 && _showSettingsTab)
        {
            Grid.SetColumn(_settingsButton, tabs.Count);
            _tabStrip.Add(_settingsButton);
        }

        // タブが 1 つで題名を隠す設定なら、タブの行そのものを出さない（切り替える相手が無い）
        _tabStrip.IsVisible = tabs.Count > 1 || ShowTabTitles;

        if (_settingsOpen && tabs.Count > 0 && _showSettingsTab)
        {
            ApplySettings();
            return;
        }

        _applying = true;
        try
        {
            // 前回のタブが残っていればそこから、無ければ先頭のタブから開く
            // （カラーピッカーのタブは選ぶとポップアップを閉じるため、開き直しでは選ばない）
            var lastIndex = tabs.FindIndex(tab => string.Equals(tab.Key, _listTabKey, StringComparison.Ordinal));
            if (lastIndex < 0 || tabs[lastIndex].IsPicker)
            {
                lastIndex = tabs.FindIndex(tab => !tab.IsPicker);
            }

            ApplyTab(tabs.Count == 0 ? -1 : Math.Max(lastIndex, 0));
        }
        finally
        {
            _applying = false;
        }

        UpdateColorToolTip(_selectedColor);
    }

    /// <summary>表示中のタブへ一覧の幅を均等割りして作り直す（右端に設定の歯車ボタンを置く）。</summary>
    /// <param name="tabs">並べるタブ。</param>
    /// <remarks>
    /// <b>表示中のタブだけを均等割りする</b>: 非表示タブを含めず、残りの幅へ配分する。<br/>
    /// <b>歯車ボタンの幅はタブへ配らない</b>: 右端に固定の幅で置く。
    /// </remarks>
    private void ConfigureTabStrip(IReadOnlyList<ColorSelectorTabSpec> tabs)
    {
        _tabStrip.Clear();
        _tabStrip.ColumnDefinitions.Clear();
        _tabStrip.Width = tabs.Count == 0 ? double.NaN : _listWidth;

        var widths = ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs, _listWidth, MeasureTabTitle, TabMinimumWidth, ColorSelectorMetrics.TabSpacing, SettingsTrailingWidth);
        for (var i = 0; i < widths.Count; i++)
        {
            _tabStrip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Pixels(widths[i]) });
        }

        if (tabs.Count == 0 || !_showSettingsTab)
        {
            return;
        }

        _tabStrip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Pixels(SettingsButtonWidth) });
    }

    /// <summary>一覧に出すタブ（題名・識別子・並べ方・並べる項目）を作る。</summary>
    /// <returns>表示するタブ。 中身の無いタブは含めない。 利用者が非表示にしたタブと利用者の並び順を反映する。</returns>
    /// <remarks>
    /// <b>表示の設定と中身を 1 か所で決める</b>: タブの有無と一覧の項目が食い違わない（空のタブを出さない）。<br/>
    /// <b>利用可能なタブへ利用者の設定を合わせる</b>: 表示の設定を変えた・カスタム タブを差し替えたときに、
    /// 消えたタブの設定を取り除き、新しいタブを表示として加える。
    /// </remarks>
    internal List<ColorSelectorTabSpec> CreateTabs()
    {
        var available = CreateAvailableTabs();
        _tabSettings = ResolveTabSettings(available);
        return [.. _tabSettings.Apply(available, _tabOrder)];
    }

    /// <summary>利用可能なタブ（利用者の表示・非表示と並び順を当てる前のタブ）を作る。</summary>
    /// <returns>表示の設定と中身から作ったタブ。 中身の無いタブは含めない。</returns>
    private List<ColorSelectorTabSpec> CreateAvailableTabs()
        => [.. ColorSelectorPresenter.CreateTabs(
            ShowCustomTabs,
            ShowThemeColorTab,
            ShowNamedColorTab,
            ShowPickerTab,
            CreateItems(),
            CustomTabs,
            ShowRepresentativeTab,
            RepresentativeViewMode,
            NamedViewMode,
            _colorSortMode)];
    /// <summary>タブの中身を作る（色名付きの一覧・色の四角の格子）。</summary>
    /// <param name="tab">タブの定義。</param>
    /// <param name="width">一覧の幅（DIP。 スクロール バーが右端へ来るようにそろえる）。</param>
    /// <param name="tabIndex">タブの位置（選択状態の更新をタブへ結び付ける）。 負の場合は登録しない。</param>
    /// <returns>タブの中身。</returns>
    /// <remarks>
    /// <b>カラーピッカーのタブは中身を持たない</b>: MewUI の <see cref="ColorPicker"/> はドロップダウンであり、
    /// ポップアップの中へ埋め込めない。 タブを選んだときに一覧を閉じてピッカーのドロップダウンを開くため、
    /// ここでは空の入れ物だけを返す（開いていない間にピッカーのログを出さない）。
    /// <b>この処理はタブを最初に表示するときだけ呼ぶ</b>（全タブを先に作らない）。
    /// </remarks>
    internal FrameworkElement CreateTabView(ColorSelectorTabSpec tab, double width, int tabIndex = -1)
    {
        return tab.IsList
            ? CreateColorList(tab, width, tabIndex)
            : CreateSwatchGrid(tab, tabIndex);
    }

    /// <summary>タブの中身の選択状態を現在の色へ合わせる処理を登録する。</summary>
    /// <param name="tabIndex">タブの位置。</param>
    /// <param name="update">選択状態を更新する処理。</param>
    private void RegisterSelectionUpdater(int tabIndex, Action update)
    {
        if (tabIndex >= 0)
        {
            _selectionUpdaters[tabIndex] = update;
        }
    }

    /// <summary>作成済みのタブの中身の選択状態を現在の色へ合わせる。</summary>
    private void UpdateSelectionInViews()
    {
        foreach (var update in _selectionUpdaters.Values)
        {
            update();
        }
    }

    /// <summary>色名付きの一覧（縦に並べてスクロールする）を作る。</summary>
    /// <param name="tab">タブの定義。</param>
    /// <param name="width">一覧の幅（DIP）。</param>
    /// <param name="tabIndex">タブの位置（選択状態の更新をタブへ結び付ける）。</param>
    /// <returns>一覧。</returns>
    /// <remarks>
    /// <b>幅をそろえる</b>: 一覧を内容の幅のまま置くと、スクロール バーがポップアップの途中に出る
    /// （タブの行だけが広いとき）。 一覧はポップアップの幅いっぱいにする。
    /// </remarks>
    private ListBox CreateColorList(ColorSelectorTabSpec tab, double width, int tabIndex)
    {
        var list = new ListBox
        {
            Width = width,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MaxHeight = ListMaxHeight,
            ItemTemplate = _itemTemplate,
            ItemsSource = ItemsView.Create(tab.Items),

            // 横スクロールは使わない（縦のスクロール バーが出ると表示幅が縮み、
            // わずかな差で横スクロール バーが現れて最後の行が隠れる。幅は行の実寸から決めている）
            HorizontalScroll = ScrollMode.Disabled,
        };
        list.SelectionChanged += _ => ApplyListSelection(list);
        RegisterSelectionUpdater(tabIndex, () => SelectCurrent(list, tab.Items));
        SelectCurrent(list, tab.Items);
        return list;
    }

    /// <summary>色の四角だけを並べた格子を作る（スクロールせずに選べる）。</summary>
    /// <param name="tab">タブの定義。</param>
    /// <param name="tabIndex">タブの位置（選択状態の更新をタブへ結び付ける）。</param>
    /// <returns>格子。</returns>
    /// <remarks>
    /// <b>行ごとに並べる</b>: 行ごとの指定があるとき（代表色・行指定のカスタム タブ）は、その行で改行した
    /// 縦の並びを返す（幅は最も長い行に合わせる）。 行ごとの指定が無いときは <see cref="ColorSelectorTabSpec.Columns"/>
    /// 列の均等な格子（<see cref="UniformGrid"/>）で折り返す。
    /// </remarks>
    private FrameworkElement CreateSwatchGrid(ColorSelectorTabSpec tab, int tabIndex)
    {
        var columns = Math.Max(1, tab.GridColumns);
        var swatches = new List<(Button Button, ColorSelectorItem Item)>();
        FrameworkElement view;
        if (tab.HasRows)
        {
            var rows = new StackPanel { Width = SwatchCellSize * columns };
            foreach (var rowItems in tab.GridRows)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                foreach (var item in rowItems)
                {
                    var button = CreateSwatch(item);
                    swatches.Add((button, item));
                    row.Add(button);
                }

                rows.Add(row);
            }

            view = rows;
        }
        else
        {
            var grid = new UniformGrid().Columns(columns);
            grid.Width = SwatchCellSize * columns;
            foreach (var item in tab.Items)
            {
                var button = CreateSwatch(item);
                swatches.Add((button, item));
                grid.Add(button);
            }

            view = grid;
        }

        RegisterSelectionUpdater(tabIndex, () =>
        {
            foreach (var (button, item) in swatches)
            {
                ApplySwatchSelection(button, item);
            }
        });
        foreach (var (button, item) in swatches)
        {
            ApplySwatchSelection(button, item);
        }

        return view;
    }

    /// <summary>格子の 1 マスを選択状態の外観にする。</summary>
    /// <param name="button">対象のボタン。</param>
    /// <param name="item">並べる色。</param>
    /// <remarks>現在の色と同じカラーコード（不透明度を含む）のとき、アクセント色の太い枠で囲む。</remarks>
    private void ApplySwatchSelection(Button button, ColorSelectorItem item)
    {
        var selected = ColorSelectorPresenter.IsSameColor(item.Value, _selectedColor);
        button.BorderThickness = selected ? 2 : 0;
        button.BorderBrush = selected ? ResolveSelectionColor() : MewColor.Transparent;
    }

    /// <summary>選択状態を示すアクセント色を取得する。</summary>
    /// <returns>アクセント色。 テーマを解決できない場合は既定の青。</returns>
    private static MewColor ResolveSelectionColor()
        => Application.IsRunning
            ? Application.Current.Theme.Palette.Accent
            : MewColor.FromRgb(0x00, 0x78, 0xD7);

    /// <summary>格子の 1 マス（色の四角）を作る。</summary>
    /// <param name="item">並べる色。</param>
    /// <returns>色の四角を入れたボタン（名前はツールチップで示す）。</returns>
    private Button CreateSwatch(ColorSelectorItem item)
    {
        var swatch = new Border
        {
            Width = SwatchSize,
            Height = SwatchSize,
            CornerRadius = 3,
            BorderBrush = MewColor.FromArgb(0x40, 0x80, 0x80, 0x80),
            BorderThickness = 1,
            Background = ColorString.TryParse(item.Value, out var color, out _)
                ? ToMewColor(color)
                : MewColor.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var button = new Button
        {
            Width = SwatchCellSize,
            Height = SwatchCellSize,
            Padding = new Thickness(2),
            Background = MewColor.Transparent,
            BorderThickness = 0,
        }.Content(swatch);
        button.ToolTip(item.ToolTipText);
        button.Click += () => ApplyItem(item);
        return button;
    }

    /// <summary>一覧の選択が変わったときに色を反映する。</summary>
    /// <param name="list">選択された一覧。</param>
    private void ApplyListSelection(ListBox list)
    {
        // 色を反映すると一覧の選択も同じ色へ更新される。 その往復を「利用者の選択」として扱わない
        if (_applying || _selecting)
        {
            return;
        }

        if (list.SelectedItem is ColorSelectorItem item)
        {
            ApplyItem(item);
        }
    }

    /// <summary>選んだ色を反映して一覧を閉じる。</summary>
    /// <param name="item">選んだ色。</param>
    private void ApplyItem(ColorSelectorItem item)
    {
        var plan = ColorSelectorPresenter.PlanItemSelection(item);

        // テーマの色は識別子を覚える（明暗・アクセントの変更へ追随させる）。 色名・カスタムは値だけを写す
        _selectedThemeColor = plan.ThemeKey;
        ApplyColor(plan.Value, raiseChanged: true);

        // 選んだら一覧を閉じる（開いたままにすると、選んだ色が一覧の裏に隠れて確認できない。 他 UI も選ぶと閉じる）
        HideList();

        // 同じ色を選び直したときも通知する（値の変更だけでは足りない用途がある）
        if (plan.RaiseApplied)
        {
            RaiseColorApplied();
        }
    }

    /// <summary><see cref="ColorApplied"/> を発生させる。</summary>
    private void RaiseColorApplied() => ColorApplied?.Invoke(this, EventArgs.Empty);

    /// <summary>一覧のタブを切り替える。</summary>
    /// <param name="index">表示するタブの索引（範囲外なら一覧を空にする）。</param>
    /// <remarks>
    /// <b>1 つだけが選ばれる</b>: タブは押すたびに状態が反転するため、選ばれたものだけを選んだ状態にし、<br/>
    /// 中身は選ばれたタブだけを表示する。
    /// </remarks>
    internal void ApplyTab(int index)
    {
        _settingsOpen = false;
        _settingsPanel.IsVisible(false);
        _switchingTabs = true;
        try
        {
            _settingsButton.IsChecked(false);
        }
        finally
        {
            _switchingTabs = false;
        }

        if (index < 0 || index >= _tabs.Count)
        {
            _listTabKey = null;
            _viewModeSegment.IsVisible(false);
            foreach (var hidden in _tabSlots)
            {
                hidden.IsVisible(false);
            }

            RefreshOpenListLayout();
            return;
        }

        var tab = _tabs[index];
        _listTabKey = tab.Key;

        // すべてのタブの状態を書くと自分で書いた通知も届くため、書き込みの間は通知を無視する
        _switchingTabs = true;
        try
        {
            for (var i = 0; i < _tabButtons.Count; i++)
            {
                _tabButtons[i].IsChecked(i == index);
            }
        }
        finally
        {
            _switchingTabs = false;
        }

        // 中身は**最初に表示するときだけ**作る（開いていないタブを作らない）
        var slot = _tabSlots[index];
        if (slot.Count == 0)
        {
            slot.Add(CreateTabView(tab, _listWidth, index));
        }

        for (var i = 0; i < _tabSlots.Count; i++)
        {
            _tabSlots[i].IsVisible(i == index);
        }

        var showViewModeSegment = tab.Key is "representative" or "named"
            || tab.Key.StartsWith("custom:", StringComparison.Ordinal);
        _viewModeSegment.IsVisible(showViewModeSegment);
        if (showViewModeSegment)
        {
            var mode = string.Equals(tab.Key, "representative", StringComparison.Ordinal)
                ? RepresentativeViewMode
                : string.Equals(tab.Key, "named", StringComparison.Ordinal)
                    ? NamedViewMode
                    : tab.Columns > 0
                        ? ColorSelectorViewMode.SwatchGrid
                        : ColorSelectorViewMode.List;
            _switchingViewModes = true;
            try
            {
                _listViewButton.IsChecked(mode == ColorSelectorViewMode.List);
                _swatchViewButton.IsChecked(mode == ColorSelectorViewMode.SwatchGrid);
            }
            finally
            {
                _switchingViewModes = false;
            }
        }

        if (_selectionUpdaters.TryGetValue(index, out var updateSelection))
        {
            updateSelection();
        }

        // タブごとに中身の高さが違うため、開いている一覧を測り直す
        // （測り直さないと、より高いタブへ切り替えたときに下端が切れる。実測）
        RefreshOpenListLayout();
    }

    /// <summary>歯車ボタンの状態が変わったときに設定タブを開く。</summary>
    /// <param name="isChecked">ボタンが選ばれた状態になったかどうか。</param>
    /// <remarks>
    /// <b>設定タブを表示している間は選んだ状態を保つ</b>: 歯車を押し直しても閉じず、別のタブを押したときに外れる。
    /// </remarks>
    private void OnSettingsButtonChanged(bool isChecked)
    {
        if (_switchingTabs)
        {
            return;
        }

        if (isChecked)
        {
            ApplySettings();
            return;
        }

        if (_settingsOpen)
        {
            _switchingTabs = true;
            try
            {
                _settingsButton.IsChecked(true);
            }
            finally
            {
                _switchingTabs = false;
            }
        }
    }

    /// <summary>設定タブ（タブの表示と並び順の設定）を開く。</summary>
    /// <remarks>
    /// <b>タブの行は残す</b>: 表示・非表示を切り替えるたびにタブの行が変わる様子を見ながら操作できる。<br/>
    /// <b>タブの中身は表示しない</b>: 設定タブを開いている間は選んだタブの一覧を隠し、見た目を切り替えるセグメントも隠す。
    /// </remarks>
    internal void ApplySettings()
    {
        if (_tabs.Count == 0 || !_showSettingsTab)
        {
            return;
        }

        _settingsOpen = true;
        _switchingTabs = true;
        try
        {
            foreach (var button in _tabButtons)
            {
                button.IsChecked(false);
            }

            _settingsButton.IsChecked(true);
        }
        finally
        {
            _switchingTabs = false;
        }

        foreach (var hidden in _tabSlots)
        {
            hidden.IsVisible(false);
        }

        _viewModeSegment.IsVisible(false);
        _settingsPanel.Width = _listWidth;
        _settingsPanel.Clear();
        _settingsPanel.Add(CreateSettingsView(_listWidth));
        _settingsPanel.IsVisible(true);

        RefreshOpenListLayout();
    }

    /// <summary>タブが押されたときに切り替える（自分で書いた通知は無視する）。</summary>
    /// <param name="index">タブの索引。</param>
    /// <remarks>
    /// <b>外れた通知でも切り替える</b>: タブは押すたびに状態が反転するため、選択中のタブを押し直すと外れる。<br/>
    /// その場合も切り替えを行い、選ばれた状態へ戻す（常に 1 つだけを選んだ状態に保つ）。<br/>
    /// <b>カラーピッカーのタブはドロップダウンを開く</b>: MewUI の <see cref="ColorPicker"/> は中身を
    /// ポップアップへ埋め込めないため、一覧を閉じてからピッカーを開く（ドロップダウンを重ねない）。
    /// </remarks>
    private void OnTabChanged(int index)
    {
        if (_switchingTabs)
        {
            return;
        }

        // **ピッカーのタブは「一覧を閉じずに候補を開く」ボタンとして扱う**: タブを切り替えると
        // 代表色が消えて選べなくなるため、**タブは代表色のまま**にしてピッカーの候補だけを開く。
        if (index >= 0 && index < _tabs.Count && _tabs[index].IsPicker)
        {
            var custom = _tabs.FindIndex(static tab => !tab.IsPicker);
            ApplyTab(custom >= 0 ? custom : index);
            OpenPicker();
            return;
        }

        ApplyTab(index);
    }

    /// <summary>カラーピッカーのドロップダウンを開く（タブ付きの一覧は閉じる）。</summary>
    /// <remarks>
    /// <b>ドロップダウンを重ねない</b>: 一覧のポップアップを閉じてからピッカーのドロップダウンを開く。
    /// アンカーは 1×1 の入れ物（右下）であり、入力欄の下へ開く。
    /// </remarks>
    private void OpenPicker()
    {
        if (FindVisualRoot() is not Window owner)
        {
            return;
        }

        if (ColorString.TryParse(_selectedColor, out var color, out _))
        {
            _picker.SelectedColor = ToMewColor(color);
        }

        if (_picker.IsDropDownOpen)
        {
            return;
        }

        // **一覧を閉じてからピッカーを開く**: 2 つのポップアップを重ねると、後から開いた側が
        // 入力を受け取れず**操作できなくなる**。 一覧は閉じ、ピッカーを閉じても一覧へ戻さない。
        HideList();
        _pickerLogStartColor = _selectedColor;
        _pickerOpenObserved = false;
        ObservePickerClose(owner);
        OpenPickerDeferred();

        // ピッカーを開いたことを残す（一覧を開いたログと対。 他 UI と同じ書式）
        _log.LogOpenPicker(_selectedColor);

    }

    /// <summary>ピッカーのドロップダウンが閉じたことを観測する（所有者の描画ごとに状態を見る）。</summary>
    /// <param name="owner">所有ウィンドウ。</param>
    /// <remarks>
    /// <b>開閉の通知が無い</b>: MewUI の <c>ColorPicker</c> は <c>IsDropDownOpen</c> の変化を通知しないため、
    /// 所有者の描画（<see cref="Window.FrameRendered"/>）のたびに状態を見て、開いた後の閉じを 1 回だけ拾う。
    /// </remarks>
    private void ObservePickerClose(Window owner)
    {
        if (ReferenceEquals(_pickerObservedOwner, owner))
        {
            return;
        }

        if (_pickerObservedOwner is { } previous)
        {
            previous.FrameRendered -= OnPickerFrameRendered;
        }

        _pickerObservedOwner = owner;
        owner.FrameRendered += OnPickerFrameRendered;
    }

    /// <summary>ピッカーの開閉を描画ごとに見て、閉じたときに 1 回だけ記録する。</summary>
    private void OnPickerFrameRendered()
    {
        if (_pickerLogStartColor is null)
        {
            return;
        }

        if (_picker.IsDropDownOpen)
        {
            _pickerOpenObserved = true;
            return;
        }

        // 開く前の描画で閉じているのを見ても、まだ操作は始まっていない
        if (!_pickerOpenObserved)
        {
            return;
        }

        if (_pickerObservedOwner is { } owner)
        {
            owner.FrameRendered -= OnPickerFrameRendered;
            _pickerObservedOwner = null;
        }

        LogPickerClosed();
    }

    /// <summary>ピッカーを閉じたときに、その操作での色の変更を 1 回だけ記録する。</summary>
    /// <remarks>
    /// <b>操作の単位で記録する</b>: ピッカーは色を動かすたびに値が変わるため、変更のたびに記録すると
    /// ログが多すぎる。 開いた時点の色から閉じた時点の色への変化を 1 行で残す（変化が無ければ出さない）。
    /// </remarks>
    private void LogPickerClosed()
    {
        if (_pickerLogStartColor is { } start)
        {
            _log.LogSettingChanged(nameof(SelectedColor), start, _selectedColor);
        }

        _pickerLogStartColor = null;
        _pickerOpenObserved = false;
    }

    /// <summary>一覧の閉鎖処理の後へピッカーのドロップダウンを回す。</summary>
    private void OpenPickerDeferred()
    {
        if (Application.IsRunning
            && Application.Current is { } app
            && app.Dispatcher is { } dispatcher)
        {
            dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
                {
                    if (!_picker.IsDropDownOpen)
                    {
                        _picker.IsDropDownOpen = true;
                    }
                });
            });
            return;
        }

        if (!_picker.IsDropDownOpen)
        {
            _picker.IsDropDownOpen = true;
        }
    }
    /// <summary>カラーピッカーの色が変わったときに色を反映する（確定操作を持たないため即時に反映する）。</summary>
    /// <param name="color">選ばれた色。</param>
    private void OnPickerColorChanged(MewColor color)
    {
        if (_applying)
        {
            return;
        }

        // 変更のたびに記録すると多すぎるため、記録はピッカーを閉じたときの 1 回だけにする
        _suppressColorLog = true;
        try
        {
            ApplyColor(
                ColorString.ToArgbHex(DrawingColor.FromArgb(color.A, color.R, color.G, color.B)),
                raiseChanged: true);
        }
        finally
        {
            _suppressColorLog = false;
        }
    }

    /// <summary>設定タブ（タブの表示と並び順の設定）の中身を作る。</summary>
    /// <param name="width">一覧の幅（DIP）。</param>
    /// <returns>設定タブの中身（タブごとのチェック ボックスとドラッグのつまみを並べたもの）。</returns>
    /// <remarks>
    /// <b>行の並びがそのままタブの並び順になる</b>: 非表示のタブも並びに残るため、隠したタブの位置も保たれる。<br/>
    /// <b>ドラッグは行の左端のつまみだけで始まる</b>: チェック ボックスや題名の操作と取り合わない。<br/>
    /// <b>並び順はドラッグを離したときに確定する</b>: 移動中は行を入れ替えて見せ、離したときにタブの行を作り直す。<br/>
    /// <b>行の付け替えでマウスのキャプチャが外れる</b>: 付け替えの間はドラッグを終えず、付け替えた後でキャプチャを取り直す。
    /// </remarks>
    private FrameworkElement CreateSettingsView(double width)
    {
        var available = CreateAvailableTabs();
        var titles = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var tab in available)
        {
            titles.TryAdd(tab.Key, tab.Title);
        }

        var rows = new StackPanel().Vertical().Spacing(SettingsRowSpacing);
        rows.Width = width;

        var entries = _tabSettings.Entries.Where(entry => titles.ContainsKey(entry.Key)).ToList();
        var order = entries.Select(static entry => entry.Key).ToList();
        var stride = SettingsRowHeight + SettingsRowSpacing;

        // ドラッグ中の状態（行のつまみの操作で共有する）
        var dragIndex = -1;
        var dragging = false;
        var startY = 0.0;
        var reordering = false;
        Border? draggedRow = null;

        // キャプチャが外れたときにドラッグを終える（行の付け替え中の一時的な解除では終えない）
        void OnCaptureLost()
        {
            if (reordering)
            {
                return;
            }

            dragIndex = -1;
            dragging = false;
            if (draggedRow is not null)
            {
                draggedRow.Opacity = 1.0;
            }
        }

        foreach (var entry in entries)
        {
            var key = entry.Key;
            Border? grip = null;
            if (_allowTabReorder)
            {
                grip = new Border
                {
                    Background = MewColor.Transparent,
                    Padding = new Thickness(4, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = "≡",
                        FontSize = CategoryTabFontSize,
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                };
            }

            var check = new CheckBox
            {
                IsChecked = entry.IsVisible,
                FontSize = CategoryTabFontSize,
                VerticalAlignment = VerticalAlignment.Center,
            };
            check.Content(titles[key]);
            check.OnCheckedChanged(isVisible => SetTabVisible(key, isVisible));

            // 題名はチェック ボックスのラベルが 1 つだけ出す（別の TextBlock を並べると二重になる）。
            // 並べ替えを使わない場合はつまみを置かない
            var rowContent = new StackPanel().Horizontal().Spacing(4);
            if (grip is not null)
            {
                rowContent.Add(grip);
            }

            rowContent.Add(check);
            var row = new Border
            {
                Height = SettingsRowHeight,
                Background = MewColor.Transparent,
                Child = rowContent,
            };
            rows.Add(row);

            if (grip is null)
            {
                continue;
            }

            grip.OnMouseDown(e =>
            {
                if (!e.LeftButton)
                {
                    return;
                }

                dragIndex = order.IndexOf(key);
                if (dragIndex < 0)
                {
                    return;
                }

                draggedRow = row;
                startY = e.GetPosition(rows).Y;
                dragging = false;
                if (grip.FindVisualRoot() is Window owner)
                {
                    owner.CaptureMouse(grip, OnCaptureLost);
                }

                e.Handled = true;
            });
            grip.OnMouseMove(e =>
            {
                if (dragIndex < 0 || draggedRow is null)
                {
                    return;
                }

                var y = e.GetPosition(rows).Y;
                if (!dragging)
                {
                    if (Math.Abs(y - startY) < SettingsDragThreshold)
                    {
                        return;
                    }

                    dragging = true;
                    draggedRow.Opacity = 0.6;
                }

                var target = Math.Clamp((int)Math.Floor(y / stride), 0, order.Count - 1);
                if (target == dragIndex)
                {
                    return;
                }

                var movedKey = order[dragIndex];
                order.RemoveAt(dragIndex);
                order.Insert(target, movedKey);

                // 行を別の位置へ付け替えるとキャプチャが外れる。 付け替えの間はドラッグを終えず、
                // 付け替えた後でキャプチャを取り直す（外れたままだと離しても確定できない）
                reordering = true;
                try
                {
                    rows.RemoveAt(dragIndex);
                    rows.Insert(target, draggedRow);
                }
                finally
                {
                    reordering = false;
                }

                dragIndex = target;
                if (grip.FindVisualRoot() is Window owner)
                {
                    owner.CaptureMouse(grip, OnCaptureLost);
                }
            });
            grip.OnMouseUp(e =>
            {
                if (dragIndex < 0)
                {
                    return;
                }

                var moved = dragging;
                dragIndex = -1;
                dragging = false;
                row.Opacity = 1.0;
                if (grip.FindVisualRoot() is Window owner)
                {
                    owner.ReleaseMouseCapture();
                }

                e.Handled = true;
                if (moved)
                {
                    ApplyTabOrder(order);
                }
            });
        }

        return rows;
    }

    /// <summary>タブの表示・非表示を変えて一覧を作り直す（設定タブを表示したまま）。</summary>
    /// <param name="key">タブの識別子。</param>
    /// <param name="isVisible">表示する場合は <see langword="true"/>。</param>
    /// <remarks>
    /// <b>共有する生の設定を更新する</b>: <c>Tag</c> がある場合は共有ストア（タグごと）を更新し、
    /// 同じ <c>Tag</c> の他のコントロールへ通知する。 自分の利用可能なタブだけで正規化した結果は書き戻さない。<br/>
    /// <b>最後の色を選べるタブは隠せない</b>: 変更できない場合は元の状態へ戻すため作り直す。
    /// </remarks>
    internal void SetTabVisible(string key, bool isVisible)
    {
        EnsureTabSettingsSubscription();
        var availableTabs = CreateAvailableTabs();
        var raw = RawTabSettings;
        var next = raw.WithVisibility(key, isVisible, availableTabs);
        if (!ReferenceEquals(next, raw))
        {
            var before = raw.Normalize(availableTabs, _tabOrder);
            var after = next.Normalize(availableTabs, _tabOrder);
            if (!string.Equals(before.ToString(), after.ToString(), StringComparison.Ordinal))
            {
                _log.LogSettingChanged("TabSettings", before.ToString(), after.ToString());
            }

            _changingOwnTabSettings = true;
            try
            {
                SetRawTabSettings(next);
            }
            finally
            {
                _changingOwnTabSettings = false;
            }
        }

        RefreshList();
    }

    /// <summary>設定タブの行の並び順をタブの並び順へ反映し、一覧を作り直す（設定タブを表示したまま）。</summary>
    /// <param name="orderedKeys">並べ替え後のタブの識別子の並び。</param>
    internal void ApplyTabOrder(IReadOnlyList<string> orderedKeys)
    {
        EnsureTabSettingsSubscription();
        var availableTabs = CreateAvailableTabs();
        var raw = RawTabSettings;
        var next = raw.WithOrder(orderedKeys, availableTabs);
        if (ReferenceEquals(next, raw))
        {
            return;
        }

        var before = raw.Normalize(availableTabs, _tabOrder);
        var after = next.Normalize(availableTabs, _tabOrder);
        if (string.Equals(before.ToString(), after.ToString(), StringComparison.Ordinal))
        {
            return;
        }

        _log.LogSettingChanged("TabSettings", before.ToString(), after.ToString());
        _changingOwnTabSettings = true;
        try
        {
            SetRawTabSettings(next);
        }
        finally
        {
            _changingOwnTabSettings = false;
        }

        RefreshList();
    }

    /// <summary>一覧のタブを作る。</summary>
    /// <param name="text">タブの文言。</param>
    /// <returns>タブ（<see cref="ToggleButton"/>）。</returns>
    /// <remarks>
    /// <b>幅は指定しない</b>: 表示中のタブへ一覧の幅を均等割りするため、ボタンごとの幅は残りの一覧幅から決まる。
    /// MewUI の <see cref="TextBlock"/> は
    /// 折り返さない文字を実寸で測るため、**横いっぱいに広げて**切る幅を配置で決めさせ、文字は中央へ寄せる。
    /// </remarks>
    private static ToggleButton CreateCategoryTab(string text) => new ToggleButton
    {
        Padding = new Thickness(4, 2),
        Height = CategoryTabHeight,
        MinHeight = CategoryTabHeight,
        HorizontalAlignment = HorizontalAlignment.Stretch,
    }.Content(new TextBlock
    {
        Text = text,
        FontSize = CategoryTabFontSize,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Center,
        TextAlignment = TextAlignment.Center,
    });

    /// <summary>リストと色の四角の格子を切り替えるセグメント ボタンを作る（WinUI 3 版と同じ寸法）。</summary>
    /// <param name="text">ボタンの文言。</param>
    /// <returns>セグメント ボタン。</returns>
    internal static ToggleButton CreateViewModeButton(string text) => new ToggleButton
    {
        Width = ViewModeButtonWidth,
        MinWidth = ViewModeButtonWidth,
        Height = ViewModeButtonHeight,
        MinHeight = ViewModeButtonHeight,
        Padding = new Thickness(6, 2),
        HorizontalAlignment = HorizontalAlignment.Center,
    }.Content(new TextBlock
    {
        Text = text,
        FontSize = CategoryTabFontSize,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    });

    /// <summary>タブの文言の文字サイズ（DIP。 5 つ並べても「テーマカラー」が収まる大きさ）。</summary>
    private const double CategoryTabFontSize = ColorSelectorMetrics.CategoryTabFontSize;

    /// <summary>タブの高さ（DIP。 WinUI 3 版と同じサイズ感にそろえる）。</summary>
    private const double CategoryTabHeight = 22;

    /// <summary>リスト表示とタイル表示の切替ボタンの幅（DIP。 WinUI 3 版と同じ）。</summary>
    private const double ViewModeButtonWidth = 105;

    /// <summary>リスト表示とタイル表示の切替ボタンの高さ（DIP。 WinUI 3 版と同じ）。</summary>
    private const double ViewModeButtonHeight = 20;

    /// <summary>一覧（ポップアップ）の幅を求める。</summary>
    /// <param name="tabs">開くタブ。</param>
    /// <returns>幅（DIP）。 枠（入力欄）・タブの行・一覧の内容のうち最も広いもの（上限なし）。</returns>
    internal double ResolveFlyoutWidth(IReadOnlyList<ColorSelectorTabSpec> tabs)
        => ResolveFlyoutWidth(Bounds.Width, tabs, ShowTabTitles, SettingsTrailingWidth);

    /// <summary>一覧（ポップアップ）の幅を求める。</summary>
    /// <param name="frameWidth">互換用の引数。 コントロールの幅を一覧へ含めないため、値を使わない。</param>
    /// <param name="tabs">開くタブ。</param>
    /// <param name="showTabTitles">タブが 1 つでも題名の行を出すかどうか。</param>
    /// <param name="trailingWidth">タブの行の右端に置く歯車ボタンの幅（DIP。 歯車ボタンを出さない場合は 0）。</param>
    /// <returns>幅（DIP）。</returns>
    /// <remarks>
    /// <b>タブの行も幅に含める</b>: 含めないと、タブの行だけが広がって一覧（とスクロール バー）が
    /// ポップアップの途中で切れる。<br/>
    /// <b>カラーピッカーのタブは中身が自分の幅を持つため含めない</b>（開いたときに広がる）。<br/>
    /// <b>表示中のタブへ幅を均等割りする</b>: 非表示タブを含めず、残りの幅へ配分する。<br/>
    /// <b>幅に上限を設けない</b>: 親ウィンドウより大きい一覧も出せる（配置は MewUI のネイティブ ポップアップが
    /// モニターの作業領域で行う）。<br/>
    /// 測る処理は切り出し、ウィンドウを持たない単体テストでも計算を検証できるようにする。
    /// </remarks>
    internal static double ResolveFlyoutWidth(
        double frameWidth,
        IReadOnlyList<ColorSelectorTabSpec> tabs,
        bool showTabTitles,
        double trailingWidth = SettingsButtonWidth)
    {
        _ = frameWidth;
        var showTabs = ColorSelectorLayoutMath.ShouldShowTabStrip(tabs.Count, showTabTitles);
        var width = 0.0;
        if (showTabs)
        {
            width = Math.Max(width, ColorSelectorLayoutMath.ResolveTabStripWidth(tabs, MeasureTabTitle, TabMinimumWidth, ColorSelectorMetrics.TabSpacing, trailingWidth));
        }

        // **格子 8 列分（256 DIP）を下限にする**: 代表色の行ごとの並び（最大 8 列）でも一覧が縮まない
        width = Math.Max(width, ColorSelectorLayoutMath.CalculateSwatchGridWidth(ColorSelectorMetrics.MinPopupSwatchColumns));

        foreach (var tab in tabs)
        {
            if (tab.IsPicker)
            {
                continue;
            }

            width = tab.IsList
                ? Math.Max(width, MeasureListContentWidth(tab.Items))
                : Math.Max(width, ColorSelectorLayoutMath.CalculateSwatchGridWidth(tab.GridColumns));
        }

        return width;
    }

    /// <summary>タブ 1 つ分の最小幅（DIP。 文言が読める下限）。</summary>
    internal const double MinTabWidth = ColorSelectorMetrics.MinTabWidth;

    /// <summary>標準タブの題名（タブの最低幅を決める）。</summary>
    private static readonly string[] s_standardTabTitles = ["代表", "色名", "テーマ", "Picker"];

    /// <summary>標準タブの題名のうち最も広い幅（すべてのタブの最低幅）。</summary>
    private static readonly Lazy<double> s_standardTabMinWidth =
        new(static () => s_standardTabTitles.Max(MeasureTabTitle));

    /// <summary>タブの最低幅（標準タブの最大幅と共通の下限の大きい方）を取得する。</summary>
    private static double TabMinimumWidth => Math.Max(MinTabWidth, s_standardTabMinWidth.Value);
    /// <summary>タブの題名に必要な幅（DIP）を求める。</summary>
    /// <param name="title">題名。</param>
    /// <returns>幅（DIP。 余白と枠を含む）。</returns>
    private static double MeasureTabTitle(string title)
    {
        var textWidth = title.Length * CategoryTabFallbackCharacterWidth;
        if (Application.IsRunning)
        {
            var probe = new TextBlock
            {
                Text = title,
                FontSize = CategoryTabFontSize,
            };
            probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            textWidth = probe.DesiredSize.Width;
        }

        return textWidth + CategoryTabHorizontalPadding;
    }

    /// <summary>一覧に並べたときの内容（行と余白）の幅を測る。</summary>
    /// <param name="entries">一覧に並べる項目。</param>
    /// <returns>内容の幅（DIP）。 測れない場合は 0。</returns>
    /// <remarks>
    /// <b>画面へ出ていない間（アプリ実行前・ヘッドレス）は測らない</b>: 文字の測定は描画のバックエンドを
    /// 要求するため、ここで測ると生成そのものが失敗する。<br/>
    /// <b>行は実際のテンプレートで測る</b>: 固定値だと文字サイズや文言を変えたときに幅が追随しない。
    /// </remarks>
    private static double MeasureListContentWidth(IReadOnlyList<ColorSelectorItem> entries)
    {
        if (!Application.IsRunning)
        {
            return 0;
        }

        var widest = 0.0;
        foreach (var entry in entries)
        {
            var row = CreateItemRow(ListFontSize);
            ApplyItemToRow(row, entry);
            row.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            widest = Math.Max(widest, row.DesiredSize.Width);
        }

        var padding = Application.Current.Theme.Metrics.ItemPadding;
        return widest + padding.Left + padding.Right + ListWidthAllowance;
    }

    /// <summary>一覧の選択を現在の色へ合わせる。</summary>
    /// <param name="list">対象の一覧。</param>
    /// <param name="entries">一覧に並べる項目。</param>
    /// <remarks>選択の書き込みで通知が届いても、利用者の選択として扱わない（<see cref="_selecting"/>）。</remarks>
    private void SelectCurrent(ListBox list, IReadOnlyList<ColorSelectorItem> entries)
    {
        _selecting = true;
        try
        {
            for (var i = 0; i < entries.Count; i++)
            {
                if (ColorSelectorPresenter.IsSameColor(entries[i].Value, _selectedColor))
                {
                    list.SelectedIndex = i;
                    return;
                }
            }

            list.SelectedIndex = -1;
        }
        finally
        {
            _selecting = false;
        }
    }

    // ====================================================================
    // 一覧の項目
    // ====================================================================

    /// <summary>一覧に並べる項目を作る（テーマの色を先頭へ置く）。</summary>
    /// <returns>表示名と適用値の組。</returns>
    /// <remarks>
    /// <b>テーマの色は開くたびに解決する</b>: 明暗の切替やアクセント色の変更に追随させるため、値を作り置きしない。<br/>
    /// 解決できない色は並べない。
    /// </remarks>
    internal List<ColorSelectorItem> CreateItems()
    {
        var themeItems = new List<ColorSelectorItem>();
        if (ShowThemeColors && Application.IsRunning)
        {
            AddThemeColors(themeItems);
        }

        return [.. ColorSelectorPresenter.CreateItems(themeItems, _colorSortMode)];
    }
    /// <summary>テーマの色（識別子と、パレットから色を取る関数）。 並び順がそのまま一覧の順序になる。</summary>
    /// <remarks>
    /// <b>識別子と取得を 1 箇所に置く</b>: 一覧の表示と <see cref="SelectedThemeColor"/> の解決が同じ出所になり、<br/>
    /// 表を 2 つ持って食い違うことがない（<see cref="ThemeColorKeys"/> も本表から作る）。
    /// </remarks>
    private static readonly (string Key, Func<Palette, MewColor> Resolve)[] s_extraThemeColors =
    [
        // MewUI にしか無い色
        ("選択の文字", static palette => palette.SelectionText),
        ("無効のアクセント", static palette => palette.DisabledAccent),
        ("アクセントの枠線（ホバー）", static palette => palette.AccentBorderHotOverlay),
        ("アクセントの枠線（押下）", static palette => palette.AccentBorderActiveOverlay),
        ("アクセントの押下", static palette => palette.AccentPressedOverlay),
        ("スクロール バー", static palette => palette.ScrollBarThumb),
        ("スクロール バー（ホバー）", static palette => palette.ScrollBarThumbHover),
        ("スクロール バー（押下）", static palette => palette.ScrollBarThumbActive),
    ];

    /// <summary>テーマの色の識別子の一覧を取得する（<see cref="SelectedThemeColor"/> へ設定できる値）。</summary>
    /// <value>この UI が並べるテーマの色の識別子（並びは一覧と同じ）。</value>
    /// <remarks>
    /// <b>利用側は本値を保存すればテーマに追随できる</b>: 色そのもの（<c>#AARRGGBB</c>）を保存すると明暗の切替に追随できない。<br/>
    /// 設定画面の選択肢を作るときにも使える（実際に並ぶのは解決できた色だけである）。
    /// </remarks>
    public static IReadOnlyList<string> ThemeColorKeys { get; } = (string[])[.. ColorSelectorThemeColors.CommonKeys, .. s_extraThemeColors.Select(static entry => entry.Key)];

    /// <summary>一覧の先頭へ並べるテーマの色を追加する（MewUI のパレットの色をすべて並べる）。</summary>
    /// <param name="items">追加先。</param>
    /// <remarks>
    /// <b>並び順は 3 UI で共通</b>: 意味の対応する色は同じ名前・同じ順にし、その UI にしか無い色を後ろへ足す<br/>
    /// （UI を替えても同じ名前の色を選べる）。<br/>
    /// <b>値は一覧を作り直すたびに解決する</b>（<c>Application.Run</c> の前はパレットが無いため、そのときは並ばない）。
    /// </remarks>
    private static void AddThemeColors(List<ColorSelectorItem> items)
        => items.AddRange(ColorSelectorThemeColors.CreateItems(ResolveThemeColors()));

    /// <summary>テーマから解決した色（共通の色 → MewUI にしか無い色）を取得する。</summary>
    /// <returns>解決できた色だけの並び。</returns>
    private static IReadOnlyList<ColorSelectorThemeColor> ResolveThemeColors()
    {
        var palette = Application.Current.Theme.Palette;
        var colors = new List<ColorSelectorThemeColor>();
        foreach (var key in ColorSelectorThemeColors.CommonKeys)
        {
            if (ToHexOrNull(ResolveCommonThemeColor(palette, key)) is { } hex)
            {
                colors.Add(new ColorSelectorThemeColor(key, hex));
            }
        }

        foreach (var (key, resolve) in s_extraThemeColors)
        {
            if (ToHexOrNull(resolve(palette)) is { } hex)
            {
                colors.Add(new ColorSelectorThemeColor(key, hex));
            }
        }

        return colors;
    }

    /// <summary>3 UI で共通の意味を持つテーマの色を、MewUI のパレットから解決する。</summary>
    /// <param name="palette">MewUI のパレット。</param>
    /// <param name="key">テーマの色の識別子。</param>
    /// <returns>テーマが決めた色。</returns>
    private static MewColor ResolveCommonThemeColor(Palette palette, string key) => key switch
    {
        "背景" => palette.WindowBackground,
        "レイヤー" => palette.ContainerBackground,
        "カード" => palette.ControlBackground,
        "コントロールの背景" => palette.ButtonFace,
        "コントロールの枠線" => palette.ControlBorder,
        "区切り線" => palette.DisabledControlBackground,
        "文字" => palette.WindowText,
        "副次テキスト" => palette.PlaceholderText,
        "無効の文字" => palette.DisabledText,
        "無効の背景" => palette.ButtonDisabledBackground,
        "アクセント" => palette.Accent,
        "アクセント（淡）" => palette.AccentHoverOverlay,
        "アクセント（濃）" => palette.AccentBorderHotOverlay,
        "アクセント文字" => palette.AccentText,
        "アクセント上の文字" => palette.AccentText,
        "選択の背景" => palette.SelectionBackground,
        "ホバーの背景" => palette.ButtonHoverBackground,
        "押下の背景" => palette.ButtonPressedBackground,
        "フォーカス" => palette.Focus,
        "エラー" => palette.Error,
        _ => MewColor.Transparent,
    };

    /// <summary>テーマの色を保存値（<c>#AARRGGBB</c>）にする（透過は項目にしない）。</summary>
    /// <param name="color">テーマが決めた色。</param>
    /// <returns><c>#AARRGGBB</c> 形式の文字列。 項目にできない場合は <see langword="null"/>。</returns>
    private static string? ToHexOrNull(MewColor color)
        => color.A == 0 ? null : ToHex(color);
    /// <summary>MewUI の色を保存値（<c>#AARRGGBB</c>）にする。</summary>
    /// <param name="color">色。</param>
    /// <returns><c>#AARRGGBB</c> 形式の文字列。</returns>
    private static string ToHex(MewColor color) => ColorString.ToArgbHex(DrawingColor.FromArgb(color.A, color.R, color.G, color.B));

    /// <summary>コアの色を MewUI の色へ写す。</summary>
    /// <param name="color">コアの色。</param>
    /// <returns>同じ ARGB を持つ MewUI の色。</returns>
    private static MewColor ToMewColor(DrawingColor color)
        => MewColor.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>一覧の 1 行（色の四角 + 名前）を作る。</summary>
    /// <param name="fontSize">行の文字サイズ（DIP）。</param>
    /// <returns>作った要素。</returns>
    private static Border CreateItemRow(double fontSize)
    {
        var swatch = new Border
        {
            Width = 14,
            Height = 14,
            CornerRadius = 2,
            BorderBrush = MewColor.FromRgb(0x80, 0x80, 0x80),
            BorderThickness = 1,
            VerticalAlignment = VerticalAlignment.Center,
        };

        return new Border
        {
            Background = MewColor.Transparent,
            Child = new StackPanel()
                .Horizontal()
                .Spacing(6)
                .Children(swatch, new TextBlock { FontSize = fontSize, VerticalAlignment = VerticalAlignment.Center }),
        };
    }

    /// <summary>一覧の 1 行へ色と名前を写す。</summary>
    /// <param name="view">テンプレートが作った要素。</param>
    /// <param name="item">項目（表示名と適用値）。</param>
    /// <remarks>
    /// <b>表示名と適用値は別である</b>: テーマの色は表示名（<c>テーマ: 背景</c>）と適用値（<c>#FFF7F8FA</c>）が異なり、<br/>
    /// 色名は両者が同じである。 行の文字には必ず表示名を書き、四角の色は適用値から解決する<br/>
    /// （適用値を書くとテーマの色だけ 16 進の文字列が並び、他 UI と表記が変わる）。
    /// </remarks>
    private static void ApplyItemToRow(FrameworkElement view, ColorSelectorItem item)
    {
        if (view is not Border { Child: StackPanel panel } || panel.Children.Count < 2
            || panel.Children[0] is not Border swatch || panel.Children[1] is not TextBlock text)
        {
            return;
        }

        text.Text = item.Label;
        swatch.Background = ColorString.TryParse(item.Value, out var color, out _)
            ? MewColor.FromArgb(color.A, color.R, color.G, color.B)
            : MewColor.Transparent;
        view.ToolTip(item.ToolTipText);
    }
}
