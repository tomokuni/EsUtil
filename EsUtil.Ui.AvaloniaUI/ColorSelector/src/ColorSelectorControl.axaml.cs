using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Reactive;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsUtil.Feature.ColorSelector;
using EsUtil.Platform.Core.Palette;
using EsUtil.Ui.AvaloniaUI.ColorSelector.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Ui.AvaloniaUI.ColorSelector;

/// <summary>色を選ぶコントロール（色名の入力・一覧からの選択・カラーピッカー）。</summary>
/// <remarks>
/// <b>標準のコンボボックスをそのまま使う</b>: 入力欄と展開ボタンは <see cref="ComboBox"/>（編集可）に任せ、
/// 展開ボタンを押したときだけ、標準の一覧の代わりにタブ付きのフライアウトを出す。
/// 入力欄の左には**現在色の四角**を重ねて「■ + 色名」に見せる（標準の入力欄は文字しか出せないため）。<br/>
/// <b>規則の所有者はコアである</b>: 受理する入力（色名・16 進・<c>+{n}%</c>）、色名の表、保存値（<c>#AARRGGBB</c>）と
/// 画面表示（<c>{色}+{不透明度%}</c>）、並び順、入力の妥当性は
/// <see cref="EsUtil.Platform.Core.Palette"/>（<see cref="ColorString"/> / <see cref="ColorEntry"/> /
/// <see cref="ColorValidation"/>）が単一所有する。 本クラスは要素の組み立てと、入力と状態の同期だけを行う。<br/>
/// <b>ツールチップ</b>: 入力欄には「色名+不透明度」と「<c>#AARRGGBB</c>」の 2 行を出す。<br/>
/// <b>カラーピッカー</b>は「Picker」タブから枠線と背景を持つ別ポップアップへ出す（色の変更をリアルタイム反映し、OK / キャンセルは表示しない）。<br/>
/// <br/>
/// **公開 API 一覧**:<br/>
/// - コンストラクタ: <see cref="ColorSelectorControl()"/><br/>
/// - 値: <see cref="SelectedColor"/> / <see cref="ColorSortMode"/> / <see cref="TextFormat"/> / <see cref="SelectedThemeColor"/><br/>
/// - 一覧の構成: <see cref="ShowRepresentativeTab"/> / <see cref="ShowNamedColorTab"/> / <see cref="ShowThemeColorTab"/> /
///   <see cref="ShowPickerTab"/> / <see cref="ShowCustomTabs"/> / <see cref="RepresentativeViewMode"/> /
///   <see cref="NamedViewMode"/> / <see cref="ShowTabTitles"/> / <see cref="CustomTabs"/><br/>
/// - 検証: <see cref="HasValidationError"/> / <see cref="ValidationErrorMessage"/> / <see cref="HighlightBorderOnError"/><br/>
/// - 外観（入力欄の文字サイズ）: <see cref="TextFontSize"/><br/>
/// - イベント: <see cref="SelectedColorChanged"/>（同じ色では発生しない） / <see cref="ColorApplied"/>（同じ色を選び直したときも発生する）<br/>
/// - ログ: <see cref="Logger"/><br/>
/// - 関連型: <see cref="ColorSortMode"/>（コア）/ <see cref="ColorTextFormat"/>（コア）/ <see cref="StringToBrushConverter"/> /
///   <see cref="ColorString"/>（コア）/ <see cref="ColorEntry"/>（コア）
/// </remarks>
public sealed partial class ColorSelectorControl : UserControl
{
    // ====================================================================
    // 依存関係プロパティ（StyledProperty）
    // ====================================================================

    /// <summary><see cref="SelectedColor"/> 依存関係プロパティ。</summary>
    public static readonly StyledProperty<string> SelectedColorProperty =
        AvaloniaProperty.Register<ColorSelectorControl, string>(nameof(SelectedColor),
            defaultValue: "White", defaultBindingMode: BindingMode.TwoWay);

    /// <summary><see cref="ColorSortMode"/> 依存関係プロパティ。</summary>
    public static readonly StyledProperty<ColorSortMode> ColorSortModeProperty =
        AvaloniaProperty.Register<ColorSelectorControl, ColorSortMode>(nameof(ColorSortMode), defaultValue: ColorSortMode.ByHue);

    /// <summary><see cref="SelectedThemeColor"/> 依存関係プロパティ。</summary>
    public static readonly StyledProperty<string?> SelectedThemeColorProperty =
        AvaloniaProperty.Register<ColorSelectorControl, string?>(
            nameof(SelectedThemeColor), defaultBindingMode: BindingMode.TwoWay);

    /// <summary><see cref="TextFormat"/> 依存関係プロパティ。</summary>
    public static readonly StyledProperty<ColorTextFormat> TextFormatProperty =
        AvaloniaProperty.Register<ColorSelectorControl, ColorTextFormat>(
            nameof(TextFormat), defaultValue: ColorTextFormat.NameWithAlpha);

    /// <summary><see cref="HasValidationError"/> 依存関係プロパティ。</summary>
    public static readonly StyledProperty<bool> HasValidationErrorProperty =
        AvaloniaProperty.Register<ColorSelectorControl, bool>(nameof(HasValidationError), defaultValue: false);

    /// <summary><see cref="ValidationErrorMessage"/> 依存関係プロパティ。</summary>
    public static readonly StyledProperty<string?> ValidationErrorMessageProperty =
        AvaloniaProperty.Register<ColorSelectorControl, string?>(nameof(ValidationErrorMessage));

    /// <summary><see cref="HighlightBorderOnError"/> 依存関係プロパティ。</summary>
    public static readonly StyledProperty<bool> HighlightBorderOnErrorProperty =
        AvaloniaProperty.Register<ColorSelectorControl, bool>(nameof(HighlightBorderOnError), defaultValue: false);


    /// <summary><see cref="TextFontSize"/> 依存関係プロパティ。</summary>
    public static readonly StyledProperty<double> TextFontSizeProperty =
        AvaloniaProperty.Register<ColorSelectorControl, double>(nameof(TextFontSize), defaultValue: double.NaN);



    // ====================================================================
    // 定数
    // ====================================================================

    // ====================================================================
    // 状態
    // ====================================================================

    /// <summary>開いている一覧（タブ付きのフライアウト）。 閉じるまで保持する。</summary>
    private Flyout? _flyout;

    /// <summary>展開ボタンの押下を受けて離すまで保持する。</summary>
    private bool _togglePressed;

    /// <summary>開いているカラーピッカーのフライアウト。 一覧とは別の上位面として保持する。</summary>
    private Flyout? _pickerFlyout;

    /// <summary>カラーピッカーのフライアウトが開いているかを取得する（テストおよび内部配線用）。</summary>
    internal bool IsPickerOpen => _pickerFlyout?.IsOpen == true;

    /// <summary>カラーピッカーのフライアウトを取得する（テストおよび内部配線用）。</summary>
    internal Flyout? PickerPopup => _pickerFlyout;

    /// <summary>色の変更ログを抑止している間かどうか（ピッカーの操作中）。</summary>
    private bool _suppressColorLog;

    /// <summary>ピッカーを開いた時点の色（閉じたときに 1 回だけ記録する）。</summary>
    private string? _pickerLogStartColor;

    /// <summary>最後に有効だった色（無効な入力の復帰先）。</summary>
    private string? _lastValidColor;

    /// <summary>代表色タブの表示モード。</summary>
    private ColorSelectorViewMode _representativeViewMode = ColorSelectorViewMode.SwatchGrid;

    /// <summary>色名タブの表示モード。</summary>
    private ColorSelectorViewMode _namedViewMode = ColorSelectorViewMode.List;

    /// <summary>入力の反映中かどうか（入力と状態の往復でイベントが循環するのを防ぐ）。</summary>
    private bool _applying;

    /// <summary>保存値の正規化中かどうか（正規化の再入を防ぐ）。</summary>
    private bool _normalizing;

    /// <summary>一覧の選択を現在の色へ合わせている間かどうか（利用者の選択として扱わない）。</summary>
    private bool _suppressListSelection;

    /// <summary>テーマの色を解決して <see cref="SelectedColor"/> へ書いている間かどうか。</summary>
    /// <remarks>解決の書き込みで「利用者が色を選び直した」と解釈してテーマの識別子を消さないために持つ。</remarks>
    private bool _resolvingThemeColor;

    /// <summary>内部ロガー。</summary>

    private ILogger _log = NullLogger.Instance;

    /// <summary>ログの接頭辞。</summary>
    private string? _logPrefix;

    // ====================================================================
    // 値
    // ====================================================================

    /// <summary>現在選択されている色（双方向バインド用）。</summary>
    /// <value>保存値は <c>#AARRGGBB</c>（アルファ先頭16進）形式（例: "#80FF0000"）。<br/>
    /// 色名や <c>+{n}%</c> 形式を設定することもできる（正規化は <see cref="ColorString"/> で行う）。<br/>
    /// 入力欄の表示は <see cref="TextFormat"/> が決める。</value>
    public string SelectedColor
    {
        get => GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>一覧の色の並び順を取得または設定する。</summary>
    /// <value>色名順 (<see cref="ColorSortMode.ByName"/>) または色相順 (<see cref="ColorSortMode.ByHue"/>)。</value>
    public ColorSortMode ColorSortMode
    {
        get => GetValue(ColorSortModeProperty);
        set => SetValue(ColorSortModeProperty, value);
    }

    /// <summary>選択中のテーマの色の識別子を取得または設定する（例: <c>背景</c>）。</summary>
    /// <value>テーマの色を選んでいるときの識別子。 色名・カラーコードを選んでいるときは null。</value>
    /// <remarks>
    /// <b>テーマの色は名前で覚える</b>: 選んだ時点の色（<c>#AARRGGBB</c>）を保存すると、明暗の切替やアクセント色の変更へ<br/>
    /// 追随できない。 本プロパティが識別子を持つ間は、<see cref="SelectedColor"/> を<b>そのときのテーマの色</b>へ<br/>
    /// 解決し直す（テーマが変わると <see cref="SelectedColor"/> も変わり、変更イベントが届く）。<br/>
    /// 利用側は本値を保存すれば、次回の起動でもテーマに追随する（テーマの色でないときは null を保存する）。
    /// </remarks>
    public string? SelectedThemeColor
    {
        get => GetValue(SelectedThemeColorProperty);
        set => SetValue(SelectedThemeColorProperty, value);
    }

    /// <summary>一覧の先頭に UI のテーマの色（背景・文字・アクセント）を並べるかどうかを取得する。</summary>
    /// <value>並べる場合は true（既定）。</value>
    /// <remarks>
    /// <b>値は UI のテーマから取る</b>: テーマの色は UI ごとに異なるため、コアの色名の表には含めない<br/>
    /// （一覧を開くたびに解決するため、明暗の切替とアクセント色の変更に追随する）。
    /// </remarks>
    /// <summary>一覧の先頭に UI のテーマの色を並べるかどうかを取得または設定する。</summary>
    /// <value>並べる場合は true（既定）。</value>
    /// <remarks>
    /// <b>値は UI のテーマから取る</b>: テーマの色は UI ごとに異なるため、コアの色名の表には含めない<br/>
    /// （一覧を作るたびに解決するため、明暗の切替とアクセント色の変更に追随する）。<br/>
    /// <b>並べない場合はコアの色名だけ</b>になる（一覧は次に開くときに作り直す）。
    /// </remarks>
    public bool ShowThemeColors
    {
        get => _showThemeColors;
        set
        {
            if (_showThemeColors == value) return;
            _showThemeColors = value;
            RefreshOpenList();
        }
    }
    private bool _showThemeColors = true;

    /// <summary>一覧のカスタム タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>中身（<see cref="CustomTabs"/>）が空のときは表示しない（タブだけが出て一覧が空になるのを防ぐ）。</remarks>
    public bool ShowCustomTabs
    {
        get => _showCustomTabs;
        set
        {
            if (_showCustomTabs == value) return;
            _showCustomTabs = value;
            RefreshOpenList();
        }
    }
    private bool _showCustomTabs = true;

    /// <summary>一覧の「代表色」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    public bool ShowRepresentativeTab
    {
        get => _showRepresentativeTab;
        set
        {
            if (_showRepresentativeTab == value) return;
            _showRepresentativeTab = value;
            RefreshOpenList();
        }
    }
    private bool _showRepresentativeTab = true;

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
    /// <remarks>タブを開くと一覧を閉じ、カラーピッカー（<c>ColorView</c>）を別のポップアップへ表示する。</remarks>
    public bool ShowPickerTab
    {
        get => _showPickerTab;
        set
        {
            if (_showPickerTab == value) return;
            _showPickerTab = value;
            RefreshOpenList();
        }
    }
    private bool _showPickerTab = true;

    /// <summary>一覧の「テーマカラー」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>テーマの色を使わないアプリでは隠せる（タブが 1 つになれば題名も隠せる）。</remarks>
    public bool ShowThemeColorTab
    {
        get => _showThemeColorTab;
        set
        {
            if (_showThemeColorTab == value) return;
            _showThemeColorTab = value;
            RefreshOpenList();
        }
    }
    private bool _showThemeColorTab = true;

    /// <summary>一覧の「色名」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    public bool ShowNamedColorTab
    {
        get => _showNamedColorTab;
        set
        {
            if (_showNamedColorTab == value) return;
            _showNamedColorTab = value;
            RefreshOpenList();
        }
    }
    private bool _showNamedColorTab = true;

    /// <summary>一覧のタブの題名を表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>
    /// <b>タブが 1 つだけのときに効く</b>: 切り替える相手が無いため、題名を省いて一覧を狭くできる。<br/>
    /// タブが 2 つ以上あるときは切り替えに必要なので、本値に関わらず表示する。
    /// </remarks>
    public bool ShowTabTitles
    {
        get => _showTabTitles;
        set
        {
            if (_showTabTitles == value) return;
            _showTabTitles = value;
            RefreshOpenList();
        }
    }
    private bool _showTabTitles = true;

    /// <summary>一覧へ追加する「カスタム」タブを取得または設定する。</summary>
    /// <value>追加するタブ。 空（既定）の場合は追加しない。</value>
    /// <remarks>
    /// <b>代表色をすぐ選べるようにする</b>: 用途ごとのタブ（例: 枠線の色）を足せる。 空のタブは表示しない。<br/>
    /// 一覧は開くたびに作るため、設定を差し替えたあとの一覧から反映される。
    /// </remarks>
    public IReadOnlyList<ColorSelectorCustomTab> CustomTabs
    {
        get => _customTabs;
        set
        {
            if (ReferenceEquals(_customTabs, value)) return;
            _customTabs = value ?? [];
            RefreshOpenList();
        }
    }
    private IReadOnlyList<ColorSelectorCustomTab> _customTabs = [];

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

    /// <summary>入力欄の表記を取得または設定する。</summary>
    /// <value>色名 + 不透明度（既定）またはカラーコード。 入力欄は編集できるため、表記と異なる形の入力も受理する。</value>
    public ColorTextFormat TextFormat
    {
        get => GetValue(TextFormatProperty);
        set => SetValue(TextFormatProperty, value);
    }

    // ====================================================================
    // 検証
    // ====================================================================

    /// <summary>バリデーションエラーが有効かどうかを取得する。</summary>
    /// <value>現在の <see cref="SelectedColor"/> が無効な場合 true。</value>
    public bool HasValidationError
    {
        get => GetValue(HasValidationErrorProperty);
        private set => SetValue(HasValidationErrorProperty, value);
    }

    /// <summary>バリデーションエラーメッセージを取得する。</summary>
    /// <value>無効な場合の理由。 有効な場合は null。</value>
    public string? ValidationErrorMessage
    {
        get => GetValue(ValidationErrorMessageProperty);
        private set => SetValue(ValidationErrorMessageProperty, value);
    }

    /// <summary>エラー時に枠線を強調するかどうかを取得または設定する。</summary>
    /// <value>true の場合、バリデーションエラー時に外周の枠線が赤くなる。</value>
    public bool HighlightBorderOnError
    {
        get => GetValue(HighlightBorderOnErrorProperty);
        set => SetValue(HighlightBorderOnErrorProperty, value);
    }

    // ====================================================================
    // 外観
    // ====================================================================


    /// <summary>入力欄の文字サイズ（DIP）を取得または設定する。</summary>
    /// <value>文字サイズ。 <see cref="double.NaN"/>（既定）の場合は親（テーマ）の値を継承する。</value>
    public double TextFontSize
    {
        get => GetValue(TextFontSizeProperty);
        set => SetValue(TextFontSizeProperty, value);
    }

    // ====================================================================
    // イベント
    // ====================================================================

    /// <summary>選択中の色が変わったときに発生する。</summary>
    /// <remarks><b>同じ値では発生しない</b>: 同じ色を選び直したことを知るには <see cref="ColorApplied"/> を使う。</remarks>
    public event EventHandler? SelectedColorChanged;

    /// <summary>一覧・カラーピッカーで色を確定したときに発生する。</summary>
    /// <remarks>
    /// <b>同じ色を選び直したときも発生する</b>: 文字単位で色が混ざった範囲を一律にそろえる用途では、
    /// <see cref="SelectedColorChanged"/>（同じ値では通知されない）だけでは足りない。
    /// 入力欄へ打ち込んだ場合は発生しない（確定はフォーカスを外したとき）。
    /// </remarks>
    public event EventHandler? ColorApplied;

    // ====================================================================
    // ログ
    // ====================================================================

    /// <summary>内部ロガーを取得または設定する。</summary>
    /// <value>ロガー。 null を設定した場合は <see cref="NullLogger"/> を使う。</value>
    public ILogger Logger
    {
        get => _log;
        set => _log = value ?? NullLogger.Instance;
    }

    /// <summary>ログの接頭辞を取得または設定する。</summary>
    /// <value>接頭辞。 null の場合は既定値を使う。</value>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
            ColorSelectorLogMessage.Prefix = value ?? ColorSelectorLogMessage.DefaultPrefix;
        }
    }

    // ====================================================================
    // コンストラクタ・初期化
    // ====================================================================

    /// <summary>コントロールを生成する。</summary>
    public ColorSelectorControl()
    {
        InitializeComponent();

        // 入力はコンボボックスの Text（編集可能）で受ける。 プログラムからの変更も同じ経路で同期する
        // （TextChanged はプログラムからの変更では発火しないため、Text プロパティの変更を直接購読する）
        _combo.GetObservable(ComboBox.TextProperty).Subscribe(new AnonymousObserver<string?>(OnTextValueChanged));
        _combo.LostFocus += OnTextLostFocus;

        // 展開ボタン（右端）の押下は自前で受ける。 標準の一覧を開かせず、タブ付きのフライアウトだけを出す
        // （標準の一覧を開いてから閉じる方式は、開閉が往復して一覧が出なかった）
        _combo.AddHandler(PointerPressedEvent, OnComboPointerPressed, RoutingStrategies.Tunnel);
        _combo.AddHandler(PointerReleasedEvent, OnComboPointerReleased, RoutingStrategies.Tunnel);
        _combo.AddHandler(KeyDownEvent, OnComboKeyDown, RoutingStrategies.Tunnel);

        if (_combo.Parent is Grid root)
        {
            root.Children.Add(_toggleArea);
        }
        _toggleArea.PointerReleased += OnToggleAreaPointerReleased;

        // 入力欄の左に現在色の四角を出すため、文字を四角の右から始める（内側の入力欄の余白を借りる）
        ApplyComboLayout();

        if (!Design.IsDesignMode)
        {
            // SelectedColor は 1 回だけ取得して初期値とバリデーションで共有する（二重 getter の排除）
            var initialColor = SelectedColor;
            _lastValidColor = initialColor;
            UpdateTextAndToolTip(initialColor);
            UpdateValidationStatus(initialColor);
        }

        ApplyTextSize();

        // テーマが変わったら、テーマの色を選んでいる間はその色を解決し直す
        ActualThemeVariantChanged += (_, _) => ReapplyThemeColor();
    }

    /// <summary>展開ボタンの幅（DIP。 コンボボックスの右端のこの範囲を自前で扱う）。</summary>
    private const double ToggleAreaWidth = 30;

    /// <summary>コンボボックスの右端を自前で扱う透明な展開操作領域。</summary>
    private readonly Border _toggleArea = new()
    {
        Width = ToggleAreaWidth,
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
        Background = Brushes.Transparent,
        ZIndex = 10000,
    };

    /// <summary>入力欄の左に出す現在色の四角の一辺（DIP）。</summary>
    private const double CurrentColorSwatchSize = 12;

    /// <summary>四角と文字の間の余白（DIP）。</summary>
    private const double CurrentColorSwatchGap = 5;

    /// <summary>入力欄の文字を右へ寄せる幅（DIP。 四角の分だけ空ける）。</summary>
    private const double TextLeftIndent = 7 + CurrentColorSwatchSize + CurrentColorSwatchGap;

    /// <summary>展開ボタンの押下を検出してタブ付きのフライアウトを出す（標準の一覧は出さない）。</summary>
    /// <param name="sender">イベント送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    /// <remarks>
    /// <b>標準の一覧を開かせない</b>: 開いてから閉じる方式は開閉が往復して一覧が出なかった。
    /// 右端の展開ボタンの範囲だけを自前で扱い、入力欄の文字を扱う左側は標準のまま残す。
    /// </remarks>
    private void OnComboPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var point = e.GetCurrentPoint(_combo);
        if (!point.Properties.IsLeftButtonPressed
            || point.Position.X < _combo.Bounds.Width - ToggleAreaWidth)
        {
            return;
        }

        e.Handled = true;
        _togglePressed = true;
    }

    /// <summary>展開ボタンを離したときにタブ付きのフライアウトを出す。</summary>
    /// <param name="sender">イベント送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnComboPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_togglePressed)
        {
            return;
        }

        _togglePressed = false;
        e.Handled = true;
        Dispatcher.UIThread.Post(ToggleList, DispatcherPriority.Background);
    }

    /// <summary>右端の展開操作領域を離したときにタブ付きの一覧を開閉する。</summary>
    private void OnToggleAreaPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Handled = true;
        Dispatcher.UIThread.Post(ToggleList, DispatcherPriority.Background);
    }

    /// <summary>キーボードの展開操作（Alt+↓ / F4）でタブ付きのフライアウトを出す。</summary>
    /// <param name="sender">イベント送信元。</param>
    /// <param name="e">キーの引数。</param>
    private void OnComboKeyDown(object? sender, KeyEventArgs e)
    {
        var altDown = e.Key == Key.Down && (e.KeyModifiers & KeyModifiers.Alt) != 0;
        if (!altDown && e.Key != Key.F4)
        {
            return;
        }

        e.Handled = true;
        Dispatcher.UIThread.Post(ToggleList, DispatcherPriority.Background);
    }

    /// <summary>タブ付きの一覧を出す。</summary>
    private void ShowListFlyout()
    {
        var tabs = CreateTabs();
        if (tabs.Count == 1 && tabs[0].IsPicker)
        {
            OpenPicker();
            return;
        }

        _flyout?.Hide();
        if (CreateListFlyout() is not { } flyout)
        {
            return;
        }

        _flyout = flyout;
        flyout.PropertyChanged += (_, e) =>
        {
            if (e.Property == FlyoutBase.IsOpenProperty
                && !flyout.IsOpen
                && ReferenceEquals(_flyout, flyout))
            {
                _flyout = null;
                _settingsOpen = false;
            }
        };
        flyout.ShowAt(_combo);

        Logger.LogOpenList(SelectedColor);
    }

    /// <summary>タブ付きの一覧を開閉する（テストおよび内部配線用）。</summary>
    /// <remarks>開いている場合は閉じ、閉じている場合は開く。</remarks>
    internal void ToggleList()
    {
        if (_flyout?.IsOpen == true)
        {
            _flyout.Hide();
            return;
        }

        ShowListFlyout();
    }

    /// <summary>タブ付きの一覧が開いているかを取得する（テストおよび内部配線用）。</summary>
    internal bool IsListOpen => _flyout?.IsOpen == true;

    /// <summary>開いている一覧の表示モードを変えたときに、表示を作り直す。</summary>
    private void RefreshOpenList()
    {
        UpdateColorToolTip(SelectedColor);
        if (_flyout?.IsOpen != true)
        {
            _flyout = null;
            return;
        }

        if (CreateListFlyout(_flyout) is not { } replacement)
        {
            _flyout.Hide();
            return;
        }
        _flyout.Content = replacement.Content;
    }

    /// <summary>カラーピッカーを一覧とは別のポップアップへ開く。</summary>
    /// <remarks>一覧を閉じてから開き、色の変更をリアルタイム反映する。 外クリックで閉じても一覧は再表示しない。</remarks>
    internal void OpenPicker()
    {
        if (_pickerFlyout is not null)
        {
            return;
        }

        _flyout?.Hide();
        Logger.LogOpenPicker(SelectedColor);
        _pickerLogStartColor = SelectedColor;

        var border = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3)),
            Padding = new Thickness(8),
            Child = ColorSelectorPickerFactory.CreateContent(
                SelectedColor,
                value =>
                {
                    // 変更のたびに記録すると多すぎるため、記録はピッカーを閉じたときの 1 回だけにする
                    _suppressColorLog = true;
                    try
                    {
                        SelectedColor = value;
                    }
                    finally
                    {
                        _suppressColorLog = false;
                    }

                    UpdateTextAndToolTip(SelectedColor);
                    RaiseColorApplied();
                },
                _pickerTabIndex,
                index => _pickerTabIndex = index,
                ColorSelectorPickerFactory.ColorViewMinWidth),
        };

        var flyout = new Flyout
        {
            Content = border,
            Placement = PlacementMode.BottomEdgeAlignedLeft,
            ShowMode = FlyoutShowMode.Standard,
            FlyoutPresenterTheme = CreateFlyoutPresenterTheme(),
        };

        flyout.PropertyChanged += (_, e) =>
        {
            if (e.Property == FlyoutBase.IsOpenProperty
                && !flyout.IsOpen
                && ReferenceEquals(_pickerFlyout, flyout))
            {
                _pickerFlyout = null;
                LogPickerClosed();
            }
        };

        _pickerFlyout = flyout;
        if (ReferenceEquals(_pickerFlyout, flyout))
        {
            flyout.ShowAt(_combo);
        }
    }

    /// <summary>カラーピッカーのポップアップを閉じる（テストおよび内部配線用）。</summary>
    internal void ClosePicker()
    {
        if (_pickerFlyout is not { } flyout)
        {
            return;
        }

        _pickerFlyout = null;
        flyout.Hide();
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
            Logger.LogSettingChanged(nameof(SelectedColor), start, SelectedColor);
        }

        _pickerLogStartColor = null;
    }

    /// <summary>入力欄（コンボボックス）の文字サイズを反映する。</summary>
    /// <remarks>未設定（NaN）は自分の値を持たせず親（テーマ）の値を継承させる。</remarks>
    private void ApplyTextSize()
    {
        if (double.IsNaN(TextFontSize))
        {
            _combo.ClearValue(TemplatedControl.FontSizeProperty);
        }
        else
        {
            _combo.FontSize = TextFontSize;
        }
    }

    /// <summary>入力欄の文字を、現在色の四角の右から始まるように寄せる。</summary>
    /// <remarks>
    /// <b>標準のコンボボックスの余白を借りる</b>: 枠と文字はコンボボックスが描くため、文字の開始位置だけを
    /// コンボボックスの左の余白で動かす（見た目を似せて作り直さない）。<br/>
    /// 文字を打っても余白は保たれる（文字の入る領域が狭くなるだけ）。
    /// </remarks>
    private void ApplyComboLayout()
        => _combo.Padding = new Thickness(
            TextLeftIndent, _combo.Padding.Top, _combo.Padding.Right, _combo.Padding.Bottom);

    /// <summary>入力欄の左の四角を現在色で塗る（「■ + 色名」に見せる）。</summary>
    /// <param name="color">表示する色（保存値）。</param>
    /// <remarks>無効な入力の間は四角を隠す（前の色を出すと、その色が選ばれていると誤解される）。</remarks>
    private void UpdateCurrentColorSwatch(string? color)
    {
        var swatch = PART_CurrentColorSwatch;
        swatch.Width = CurrentColorSwatchSize;
        swatch.Height = CurrentColorSwatchSize;

        if (ColorString.TryParse(color, out var parsed, out _))
        {
            swatch.Background = new SolidColorBrush(
                Avalonia.Media.Color.FromArgb(parsed.A, parsed.R, parsed.G, parsed.B));
            swatch.IsVisible = true;
            return;
        }

        swatch.IsVisible = false;
    }

    /// <summary>テーマの色を選んでいる間、そのときのテーマの色へ解決し直す。</summary>
    private void ReapplyThemeColor()
    {
        if (SelectedThemeColor is { } key && TryResolveThemeColor(key, out var hex))
        {
            ApplyResolvedThemeColor(hex);
        }
    }

    /// <summary>解決したテーマの色を <see cref="SelectedColor"/> へ書く（識別子は消さない）。</summary>
    /// <param name="hex">解決した色（<c>#AARRGGBB</c>）。</param>
    private void ApplyResolvedThemeColor(string hex)
    {
        if (string.Equals(SelectedColor, hex, StringComparison.Ordinal))
        {
            return;
        }

        _resolvingThemeColor = true;
        try
        {
            SelectedColor = hex;
        }
        finally
        {
            _resolvingThemeColor = false;
        }
    }

    /// <summary>テーマの色の識別子から、そのときのテーマの色を解決する。</summary>
    /// <param name="key">識別子（例: <c>背景</c>）。</param>
    /// <param name="hex">解決した色（<c>#AARRGGBB</c>）。</param>
    /// <returns>解決できた場合は true（その UI に無い色は false）。</returns>
    /// <remarks>
    /// <b>一覧を作る処理と同じ解決を使う</b>: テーマの色の値は一覧を作るたびに UI から読むため、<br/>
    /// 別の表を持つと一覧の表示と解決した色が食い違う。
    /// </remarks>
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

    /// <summary><see cref="_combo"/>（入力欄を兼ねるコンボボックス）。</summary>
    private ComboBox _combo => PART_Combo;

    // ====================================================================
    // プロパティ変更
    // ====================================================================

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SelectedColorProperty)
        {
            // change.NewValue / OldValue は StyledProperty<string> により常に string（分岐なし）
            var color = (string)change.NewValue!;

            // 保存値は #AARRGGBB へ正規化する（色名や #RRGGBB を設定しても保存値の形を保つ）。
            // 正規化した値の通知で残りの処理を行う（同じ処理を 2 回書かない）
            var normalized = ColorString.ToArgbHex(color);
            if (!_normalizing && !string.Equals(normalized, color, StringComparison.Ordinal))
            {
                _normalizing = true;
                try
                {
                    SetCurrentValue(SelectedColorProperty, normalized);
                }
                finally
                {
                    _normalizing = false;
                }

                return;
            }

            // 色を直接選び直したらテーマの識別子は外す（テーマの解決で書いた場合は除く）。
            // 利用者が入力欄へ打ち込んだ場合もここへ来る（_applying の間は入力欄と往復しているだけなので外さない）
            if (!_resolvingThemeColor && !_applying && SelectedThemeColor is not null)
            {
                SetCurrentValue(SelectedThemeColorProperty, null);
            }

            // ピッカーの操作中は変更のたびに記録しない（閉じたときに 1 回だけ記録する）
            if (!_suppressColorLog)
            {
                Logger.LogSettingChanged(nameof(SelectedColor), (string)change.OldValue!, color);
            }

            RaiseSelectedColorChanged();

            // 解析は 1 回だけ行い、最終有効値の追跡とバリデーション更新で共有する（二重解析の排除）。
            // **利用者が付けた色名も有効として扱う**: 入力欄にはその名前（例: 「黒」）が出るため、
            // 貼り付けたときに無効と表示されるのは矛盾する
            var valid = ColorValidation.IsValid(color, ResolveCustomNameValue);
            if (valid)
            {
                _lastValidColor = color;
            }

            UpdateValidationStatusCore(color, valid);

            // 入力欄の左の四角は入力のたびに追随させる（文字を打っている間も現在の色が分かる）
            UpdateCurrentColorSwatch(color);

            // 開いている一覧の選択状態も現在の色へ追随させる
            UpdateOpenListSelection(color);

            // 入力中の文字を打ち消さないよう、入力欄からの反映では書き戻さない
            if (!_applying)
            {
                UpdateTextAndToolTip(color);
            }
        }
        else if (change.Property == SelectedThemeColorProperty)
        {
            // 識別子を設定されたら、そのときのテーマの色へ解決する（テーマが変わると OnThemeChanged が解決し直す）
            if (change.NewValue is string key && TryResolveThemeColor(key, out var hex))
            {
                ApplyResolvedThemeColor(hex);
            }
        }
        else if (change.Property == TextFormatProperty)
        {
            UpdateTextAndToolTip(SelectedColor);
        }
        else if (change.Property == HighlightBorderOnErrorProperty)
        {
            UpdateBorderValidationVisual();
        }
        else if (change.Property == TextFontSizeProperty)
        {
            ApplyTextSize();
        }
        else if (change.Property == TagProperty)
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

        if (Dispatcher.UIThread.CheckAccess())
        {
            RefreshOpenList();
        }
        else
        {
            Dispatcher.UIThread.Post(RefreshOpenList);
        }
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

    // ====================================================================
    // 入力イベント処理・非公開 UI ロジック
    // ====================================================================

    /// <summary>入力欄へ色の表記とツールチップを反映する。</summary>
    /// <param name="color">表示する色（保存値）。</param>
    /// <remarks>
    /// ツールチップは「カラーコード （表示色名+n%）」の 1 行を出す（表示色名は一致する色を定義するタブから列挙する）。<br/>
    /// <b>カスタム タブの色名を優先する</b>: 利用者が付けた名前（例: 枠線の赤）で表示されるため、
    /// 色コードだけを見比べなくても意図した色かどうかが分かる。
    /// </remarks>
    private void UpdateTextAndToolTip(string? color)
    {
        _applying = true;
        try
        {
            var normalized = ColorString.ToArgbHex(color);

            // テーマの色を選んでいる間は識別子を出す（色を写すと、テーマに追随していることが分からない）
            _combo.Text = SelectedThemeColor is { } key
                ? ColorSelectorThemeColors.LabelPrefix + key
                : FormatDisplayText(normalized);

            UpdateColorToolTip(normalized);
            UpdateCurrentColorSwatch(normalized);
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>入力欄のツールチップを現在の色へ合わせる。</summary>
    /// <param name="color">表示する色（保存値）、または正規化前の値。</param>
    private void UpdateColorToolTip(string? color)
    {
        var normalized = ColorString.ToArgbHex(color);
        ToolTip.SetTip(_combo, ColorSelectorPresenter.FormatColorToolTip(normalized, CreateAvailableTabs()));
    }

    /// <summary>入力欄へ出す文字列を決める（カスタム タブの色名を優先する）。</summary>
    /// <param name="normalized">保存値（<c>#AARRGGBB</c>）。</param>
    /// <returns>表示する文字列。</returns>
    /// <remarks>不透明度があるときは色名へ <c>+{n}%</c> を足す（色名だけでは不透明度が伝わらない）。</remarks>
    private string FormatDisplayText(string normalized)
        => ColorSelectorPresenter.FormatDisplayText(normalized, TextFormat, CustomTabs);

    /// <summary>利用者が付けた色名（カスタム タブの名前）を保存値へ解決する。</summary>
    /// <param name="text">入力された色名。</param>
    /// <returns>解決した保存値。 見つからない場合は <see langword="null"/>。</returns>
    private string? ResolveCustomNameValue(string? text)
        => ColorSelectorPresenter.ResolveCustomNameValue(text, CustomTabs);

    /// <summary>入力欄の変更を <see cref="SelectedColor"/> へ反映する。</summary>
    /// <param name="text">入力欄の文字列。</param>
    private void OnTextValueChanged(string? text)
    {
        if (_applying)
        {
            return;
        }

        _applying = true;
        try
        {
            SelectedColor = text ?? string.Empty;
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>フォーカス喪失時、無効な色を最終有効値に戻す。</summary>
    /// <param name="sender">イベント送信元。</param>
    /// <param name="e">イベント引数。</param>
    /// <remarks>
    /// 最終有効値が存在し現在の値が無効な場合は復帰する（復帰後の再検証は
    /// <see cref="OnPropertyChanged(AvaloniaPropertyChangedEventArgs)"/> が行う）。<br/>
    /// 解析は 1 回だけ行い、復帰判定・バリデーション更新・ログ判定で共有する。
    /// </remarks>
    private void OnTextLostFocus(object? sender, RoutedEventArgs e)
    {
        var color = SelectedColor;
        var valid = ColorValidation.IsValid(color, ResolveCustomNameValue);
        var hasLastValid = _lastValidColor is not null;

        // 無効な入力を最終有効値へ復帰するかは純粋関数（ColorValidation.ShouldRecover）で判定する
        if (ColorValidation.ShouldRecover(valid, hasLastValid))
        {
            // 無効な入力は最終有効値へ復帰する（再検証は OnPropertyChanged が行う）
            color = _lastValidColor!;
            SelectedColor = color;
            UpdateTextAndToolTip(color);
        }
        else
        {
            UpdateValidationStatusCore(color, valid);
        }

        // ログ用の最終有効性（復帰時は復帰値が有効なため true）
        Logger.LogLostFocus(color, valid || hasLastValid);
    }

    /// <summary>一覧の最大の高さ（DIP）。</summary>
    private const double ListMaxHeight = 360;

    /// <summary>一覧の幅に足す余白（DIP。 枠・項目の左右の余白・スクロール バー）。</summary>
    private const double ListChromeWidth = 28;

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

    /// <summary>設定タブを表示しているかどうかを取得する（テストおよび内部配線用）。</summary>
    internal bool IsSettingsOpen => _settingsOpen;

    /// <summary>利用者のタブ設定の実効値を取得する（テストからの検証用）。</summary>
    internal ColorSelectorTabSettings TabSettings => _tabSettings;

    /// <summary>直近に選んだカラーピッカーのタブ（次に開いたときに同じタブから始める）。</summary>
    private int _pickerTabIndex;

    /// <summary>一覧の分類を切り替えるタブを作る。</summary>
    /// <param name="text">タブの文言。</param>
    /// <returns>タブ（<see cref="ToggleButton"/>）。</returns>
    /// <remarks>
    /// 片方だけが選ばれるよう、切り替えは一覧を開く処理の <c>ApplyTab</c> が両方の状態を書く。<br/>
    /// <b>幅は指定しない</b>: 表示中のタブへ一覧の幅を均等割りするため、ボタンごとの幅は残りの一覧幅から決まる。
    /// </remarks>
    private static ToggleButton CreateCategoryTab(string text) => new()
    {
        Content = new TextBlock
        {
            Text = text,
            FontSize = CategoryTabFontSize,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        },
        Padding = s_categoryTabPadding,
        Height = CategoryTabHeight,
        MinHeight = CategoryTabHeight,
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
        HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        IsChecked = false,
    };

    /// <summary>タブの高さ（DIP。 WinUI 3 版と同じサイズ感にそろえる）。</summary>
    private const double CategoryTabHeight = 22;

    /// <summary>タブの文言の文字サイズ（DIP。 5 つ並べても「テーマカラー」が収まる大きさ）。</summary>
    private const double CategoryTabFontSize = ColorSelectorMetrics.CategoryTabFontSize;

    /// <summary>タブの内側の余白（DIP。 詰めて文字の入る幅を稼ぐ）。</summary>
    private static readonly Thickness s_categoryTabPadding = new(4, 2);

    /// <summary>タブの行を作る（タブごとの幅で並べ、右端に設定の歯車ボタンを置く）。</summary>
    /// <param name="tabs">並べるタブ。</param>
    /// <param name="width">一覧の幅（DIP）。</param>
    /// <param name="settingsButton">右端に置いた設定（歯車）ボタン。</param>
    /// <returns>タブの行。</returns>
    /// <remarks>
    /// <b>各タブは「標準タブの題名の最大幅」を下回らない</b>: 代表 / 色名 / テーマ / Picker の最大幅を最低幅にする。<br/>
    /// <b>長いカスタム題名は実寸へ広げる</b>: 最低幅を超える題名は省略せず、その幅を使う。<br/>
    /// <b>上限の幅に収まらないときは按分して詰める</b>: はみ出すとタブが一覧の外へ描かれる。<br/>
    /// 余りは表示中のタブへ均等に配る。 設定の歯車ボタンの幅はタブへ配らず、右端に固定の幅で置く。
    /// </remarks>
    private Grid CreateTabStrip(IReadOnlyList<ColorSelectorTabSpec> tabs, double width, out ToggleButton settingsButton)
    {
        var strip = new Grid
        {
            ColumnSpacing = TabSpacing,
            Width = width,
        };
        var widths = ColorSelectorLayoutMath.ResolveTabColumnWidths(tabs, width, MeasureTabTitle, TabMinimumWidth, ColorSelectorMetrics.TabSpacing, SettingsTrailingWidth);
        for (var i = 0; i < widths.Count; i++)
        {
            strip.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(widths[i], GridUnitType.Pixel)));
        }

        settingsButton = CreateSettingsButton();
        if (_showSettingsTab)
        {
            strip.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(SettingsButtonWidth, GridUnitType.Pixel)));
        }

        return strip;
    }

    /// <summary>タブの行の右端に置く設定（歯車）ボタンの幅（DIP）。</summary>
    private const double SettingsButtonWidth = ColorSelectorMetrics.TabSettingsButtonWidth;

    /// <summary>タブの行の右端に置く設定（歯車）ボタンを作る。</summary>
    /// <returns>設定タブを開くボタン。</returns>
    /// <remarks>押すと一覧の本文が設定タブ（タブの表示と並び順の設定）へ切り替わる。</remarks>
    private static ToggleButton CreateSettingsButton()
    {
        var button = new ToggleButton
        {
            Content = new TextBlock
            {
                Text = "⚙",
                FontSize = CategoryTabFontSize,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            },
            Padding = new Thickness(0),
            Width = SettingsButtonWidth,
            MinWidth = SettingsButtonWidth,
            Height = CategoryTabHeight,
            MinHeight = CategoryTabHeight,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
            IsChecked = false,
        };
        ToolTip.SetTip(button, "タブの表示と並び順");
        return button;
    }

    /// <summary>フライアウトの余白を詰め、枠線をコンボボックスのドロップダウンと同じ見た目にする。</summary>
    /// <returns>FlyoutPresenter のテーマ。</returns>
    /// <remarks>
    /// <b>標準のテーマを土台にする</b>: テーマを丸ごと置き換えると、外周の描画（Border + ScrollViewer）が
    /// 失われる。 標準の <see cref="FlyoutPresenter"/> のテーマを <c>BasedOn</c> で継承し、
    /// <b>余白だけ</b>を 0 にする（中身の幅を確定させるため）。<br/>
    /// <b>枠線・地色はコンボボックスのドロップダウンの資源を使う</b>: 標準のフライアウトは
    /// <c>FlyoutBorderThemeBrush</c> / <c>FlyoutPresenterBackground</c> を使うため、入力欄と並べると
    /// 枠線の色と地色が食い違う。 コンボボックスのドロップダウンと同じ資源
    /// （<c>ComboBoxDropDownBackground</c> / <c>ComboBoxDropDownBorderBrush</c> /
    /// <c>ComboBoxDropdownBorderThickness</c> / <c>OverlayCornerRadius</c>）へそろえる。
    /// </remarks>
    private Avalonia.Styling.ControlTheme? CreateFlyoutPresenterTheme()
    {
        // 標準のテーマを見つけられない環境（テーマを適用していない）では、自前のテーマを作らず
        // 標準のまま使う（雛形の無いテーマにすると枠線も地色も描かれない）
        if (ResolveStandardFlyoutPresenterTheme() is not { } standard)
        {
            return null;
        }

        var theme = new Avalonia.Styling.ControlTheme(typeof(FlyoutPresenter))
        {
            BasedOn = standard,
        };
        theme.Setters.Add(new Avalonia.Styling.Setter(
            TemplatedControl.PaddingProperty,
            new Thickness(0)));

        // ウィンドウより大きい一覧を出せるよう、標準テーマの FlyoutThemeMaxWidth による上限を外す
        theme.Setters.Add(new Avalonia.Styling.Setter(
            Avalonia.Layout.Layoutable.MaxWidthProperty,
            double.PositiveInfinity));

        AddDropdownResourceSetter(theme, "ComboBoxDropDownBackground", TemplatedControl.BackgroundProperty);
        AddDropdownResourceSetter(theme, "ComboBoxDropDownBorderBrush", TemplatedControl.BorderBrushProperty);
        AddDropdownResourceSetter(theme, "ComboBoxDropdownBorderThickness", TemplatedControl.BorderThicknessProperty);
        AddDropdownResourceSetter(theme, "OverlayCornerRadius", TemplatedControl.CornerRadiusProperty);
        return theme;
    }

    /// <summary>テーマの資源が見つかれば、その値をテーマの setter として追加する。</summary>
    /// <param name="theme">追加先のテーマ。</param>
    /// <param name="key">資源のキー。</param>
    /// <param name="property">設定するプロパティ。</param>
    private void AddDropdownResourceSetter(
        Avalonia.Styling.ControlTheme theme,
        string key,
        Avalonia.AvaloniaProperty property)
    {
        if (this.TryFindResource(key, out var value) && value is not null)
        {
            theme.Setters.Add(new Avalonia.Styling.Setter(property, value));
        }
    }

    /// <summary>標準の <see cref="FlyoutPresenter"/> のテーマを解決する。</summary>
    /// <returns>標準のテーマ。 見つからない場合は null。</returns>
    private Avalonia.Styling.ControlTheme? ResolveStandardFlyoutPresenterTheme()
        => this.TryFindResource(typeof(FlyoutPresenter), out var value)
            && value is Avalonia.Styling.ControlTheme theme
            ? theme
            : null;

    /// <summary>リストと色の四角の格子を切り替えるセグメントを作る（WinUI 3 版と同じ配置）。</summary>
    /// <returns>切り替えセグメント。</returns>
    /// <remarks>
    /// <b>幅を固定し、区画の中央へ置く</b>: 横幅いっぱいへ引き伸ばすと、タブの行と見た目が揃わない。
    /// WinUI 3 版と同じ幅（<see cref="ViewModeButtonWidth"/>）・高さ（<see cref="ViewModeButtonHeight"/>）にし、
    /// 2 等分した区画のそれぞれ中央へ置く。
    /// </remarks>
    private static Grid CreateViewModeSegment(out ToggleButton listButton, out ToggleButton swatchButton)
    {
        listButton = CreateViewModeButton("リスト表示");
        swatchButton = CreateViewModeButton("タイル表示");

        var segment = new Grid
        {
            ColumnSpacing = 2,
            IsVisible = false,
        };
        segment.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        segment.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        Grid.SetColumn(listButton, 0);
        Grid.SetColumn(swatchButton, 1);
        segment.Children.Add(listButton);
        segment.Children.Add(swatchButton);
        return segment;
    }

    /// <summary>表示モードの切替ボタンを作る（WinUI 3 版と同じ寸法）。</summary>
    /// <param name="text">ボタンの文言。</param>
    /// <returns>切替ボタン。</returns>
    private static ToggleButton CreateViewModeButton(string text) => new()
    {
        Content = new TextBlock
        {
            Text = text,
            FontSize = CategoryTabFontSize,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        },
        Padding = s_categoryTabPadding,
        Width = ViewModeButtonWidth,
        MinWidth = ViewModeButtonWidth,
        Height = ViewModeButtonHeight,
        MinHeight = ViewModeButtonHeight,
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
        HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
    };

    /// <summary>表示モードの切替ボタンの幅（DIP。 WinUI 3 版と同じ）。</summary>
    private const double ViewModeButtonWidth = 105;

    /// <summary>表示モードの切替ボタンの高さ（DIP。 WinUI 3 版と同じ）。</summary>
    private const double ViewModeButtonHeight = 20;

    /// <summary>色の四角の一辺（DIP。 格子のセル）。</summary>
    private const double SwatchCellSize = ColorSelectorMetrics.SwatchCellSize;

    /// <summary>一覧のポップアップ（タブ + 選んだタブの中身）を作る。</summary>
    /// <returns>作ったポップアップ。 表示できるタブが 1 つも無い場合は null。</returns>
    /// <remarks>
    /// <b>タブは分類だけを切り替える</b>: テーマの色が多いため、1 つの一覧へ混ぜると色名を探しにくい。<br/>
    /// <b>タブの並びは「代表色 → 色名 → テーマカラー → Picker」</b>で、カスタム タブは後ろへ足す。<br/>
    /// 前回選んだタブから開く（同じ用途で続けて選ぶときに切り替えの手間を省く）。<br/>
    /// <b>タブが 1 つなら題名を隠せる</b>（<see cref="ShowTabTitles"/>）。 切り替える相手が無いため、一覧を狭くできる。
    /// </remarks>
    internal Flyout? CreateListFlyout(Flyout? hostFlyout = null)
    {
        // 設定タブ（歯車ボタンから開くタブ）には非表示のタブも並べるため、利用可能なタブと表示するタブを分けて作る
        if (!_showSettingsTab)
        {
            _settingsOpen = false;
        }

        var availableTabs = CreateAvailableTabs();
        _tabSettings = ResolveTabSettings(availableTabs);
        var tabs = new List<ColorSelectorTabSpec>(_tabSettings.Apply(availableTabs, _tabOrder));
        if (tabs.Count == 0)
        {
            return null;
        }

        // 一覧の幅は**開く前に決める**（タブの行・一覧の内容のうち最も広いもの。 コントロールの幅は含めない）。
        // 決めずに置くとタブの行だけが広がり、スクロール バーがフライアウトの途中に出る。
        // 幅は**固定しない**: カスタム タブの数・題名・一覧の内容に応じて変わり、上限は設けない（親ウィンドウの外へはみ出してよい）。
        var width = ResolveFlyoutWidth(tabs);

        var tabStrip = CreateTabStrip(tabs, width, out var settingsButton);
        var viewModeSegment = CreateViewModeSegment(out var listViewButton, out var swatchViewButton);

        // 中身へ**確定した幅**を与える（MinWidth では足りない）: フライアウトの外側の ScrollViewer は
        // 内容を横方向に無限幅で測るため、幅が確定していないとタブの行が自然幅まで広がり、
        // フライアウト自身に横スクロール バーが出る。
        var body = new Panel { Width = width };

        // 設定タブ（歯車ボタンから開くタブ）の入れ物。 中身は表示するときに作る
        var settingsSlot = new Panel { IsVisible = false };
        body.Children.Add(settingsSlot);
        var panel = new StackPanel
        {
            Spacing = 6,
            Width = width,
            Background = ResolveThemeBrush("SystemControlBackgroundChromeMediumLowBrush")
                ?? ResolveThemeBrush("SystemControlBackgroundAltHighBrush")
                ?? Brushes.White,
        };

        // ▼ はコンボボックスの右端にあるため、左端を揃えて開く（右端を揃えると一覧が左へ大きくずれる）
        var flyout = new Flyout
        {
            Content = panel,
            Placement = PlacementMode.BottomEdgeAlignedLeft,
            ShowMode = FlyoutShowMode.Standard,
            FlyoutPresenterTheme = CreateFlyoutPresenterTheme(),
        };
        var targetFlyout = hostFlyout ?? flyout;

        var tabButtons = new List<ToggleButton>(tabs.Count);
        var slots = new List<Panel>(tabs.Count);
        for (var i = 0; i < tabs.Count; i++)
        {
            var index = i;
            var button = CreateCategoryTab(tabs[i].Title);
            button.Click += (_, _) => ApplyTab(index);
            tabButtons.Add(button);
            Grid.SetColumn(button, i);
            tabStrip.Children.Add(button);

            // 中身は開いたときに作る（カラーピッカーを開いていないのに生成しない）
            var slot = new Panel { IsVisible = false };
            slots.Add(slot);
            body.Children.Insert(slots.Count - 1, slot);
        }

        // タブの右端に設定の歯車ボタンを置く（列は CreateTabStrip が加えている）
        if (_showSettingsTab)
        {
            Grid.SetColumn(settingsButton, tabs.Count);
            tabStrip.Children.Add(settingsButton);
        }

        settingsButton.Click += (_, _) => ApplySettings();

        if (tabs.Count > 1 || ShowTabTitles)
        {
            panel.Children.Add(tabStrip);
        }

        if (tabs.Any(static tab => tab.Key is "representative" or "named" || tab.Key.StartsWith("custom:", StringComparison.Ordinal)))
        {
            panel.Children.Add(viewModeSegment);
        }

        panel.Children.Add(body);

        listViewButton.Click += (_, _) => ApplyViewMode(ColorSelectorViewMode.List);
        swatchViewButton.Click += (_, _) => ApplyViewMode(ColorSelectorViewMode.SwatchGrid);

        if (_settingsOpen)
        {
            ApplySettings();
        }
        else
        {
            var lastIndex = tabs.FindIndex(tab => string.Equals(tab.Key, _listTabKey, StringComparison.Ordinal));
            ApplyTab(lastIndex >= 0 ? lastIndex : 0);
        }

        return flyout;

        void ApplyTab(int index)
        {
            _settingsOpen = false;
            settingsButton.IsChecked = false;
            settingsSlot.IsVisible = false;

            if (tabs[index].IsPicker)
            {
                var representative = tabs.FindIndex(static tab => !tab.IsPicker);
                if (representative >= 0)
                {
                    ApplyTab(representative);
                }

                targetFlyout.Hide();
                OpenPicker();
                return;
            }

            _listTabKey = tabs[index].Key;
            if (slots[index].Children.Count == 0)
            {
                slots[index].Children.Add(CreateTabView(tabs[index], targetFlyout, width));
            }

            for (var i = 0; i < tabButtons.Count; i++)
            {
                tabButtons[i].IsChecked = i == index;
                slots[i].IsVisible = i == index;
            }

            var showViewModeSegment = tabs[index].Key is "representative" or "named"
                || tabs[index].Key.StartsWith("custom:", StringComparison.Ordinal);
            viewModeSegment.IsVisible = showViewModeSegment;
            if (showViewModeSegment)
            {
                var mode = string.Equals(tabs[index].Key, "representative", StringComparison.Ordinal)
                    ? RepresentativeViewMode
                    : string.Equals(tabs[index].Key, "named", StringComparison.Ordinal)
                        ? NamedViewMode
                        : tabs[index].Columns > 0
                            ? ColorSelectorViewMode.SwatchGrid
                            : ColorSelectorViewMode.List;
                listViewButton.IsChecked = mode == ColorSelectorViewMode.List;
                swatchViewButton.IsChecked = mode == ColorSelectorViewMode.SwatchGrid;
            }
        }

        void ApplySettings()
        {
            if (!_showSettingsTab)
            {
                return;
            }

            _settingsOpen = true;
            for (var i = 0; i < tabButtons.Count; i++)
            {
                tabButtons[i].IsChecked = false;
                slots[i].IsVisible = false;
            }

            settingsSlot.Children.Clear();
            settingsSlot.Children.Add(CreateSettingsView(availableTabs, width));
            settingsSlot.IsVisible = true;
            settingsButton.IsChecked = true;
            viewModeSegment.IsVisible = false;
        }

        void ApplyViewMode(ColorSelectorViewMode mode)
        {
            var index = tabs.FindIndex(tab => string.Equals(tab.Key, _listTabKey, StringComparison.Ordinal));
            if (index < 0)
            {
                return;
            }

            var tab = tabs[index];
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

            tabs[index] = ColorSelectorPresenter.ResolveTabForViewMode(tab, mode);
            listViewButton.IsChecked = !isGrid;
            swatchViewButton.IsChecked = isGrid;
            slots[index].Children.Clear();
            slots[index].Children.Add(CreateTabView(tabs[index], targetFlyout, width));
        }
    }

    /// <summary>設定タブの 1 行の高さ（DIP）。</summary>
    private const double SettingsRowHeight = 26;

    /// <summary>設定タブの行と行の間の余白（DIP）。</summary>
    private const double SettingsRowSpacing = 2;

    /// <summary>設定タブで行の並び替えを始める移動量（DIP）。</summary>
    private const double SettingsDragThreshold = 4;

    /// <summary>設定タブ（タブの表示と並び順の設定）の中身を作る。</summary>
    /// <param name="availableTabs">利用可能なタブ（非表示のタブも含む。 題名の出所）。</param>
    /// <param name="width">一覧の幅（DIP）。</param>
    /// <returns>設定タブの中身。</returns>
    /// <remarks>
    /// <b>行の並びがそのままタブの並び順になる</b>: 非表示のタブも並びに残るため、隠したタブの位置も保たれる。<br/>
    /// <b>ドラッグは行の左端のつまみだけで始まる</b>: チェック ボックスや題名の操作と取り合わない。<br/>
    /// <b>並び順はドラッグを離したときに確定する</b>: 移動中は行を入れ替えて見せ、離したときにタブの行を作り直す。<br/>
    /// <b>行の付け替えでポインターのキャプチャが外れる</b>: 付け替えの間はドラッグを終えず、付け替えた後でキャプチャを取り直す。
    /// </remarks>
    private Control CreateSettingsView(IReadOnlyList<ColorSelectorTabSpec> availableTabs, double width)
    {
        var titles = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var tab in availableTabs)
        {
            titles.TryAdd(tab.Key, tab.Title);
        }

        var rows = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Vertical,
            Spacing = SettingsRowSpacing,
            Width = width,
        };

        var entries = _tabSettings.Entries.Where(entry => titles.ContainsKey(entry.Key)).ToList();
        var order = entries.Select(static entry => entry.Key).ToList();
        var stride = SettingsRowHeight + SettingsRowSpacing;

        // ドラッグ中の状態（行のつまみの操作で共有する）
        var dragIndex = -1;
        var dragging = false;
        var startY = 0.0;
        var reordering = false;
        Border? draggedRow = null;

        foreach (var entry in entries)
        {
            var key = entry.Key;
            Border? grip = null;
            if (_allowTabReorder)
            {
                grip = new Border
                {
                    Background = Brushes.Transparent,
                    Padding = new Thickness(4, 0),
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
                    Cursor = new Cursor(StandardCursorType.SizeAll),
                    Child = new TextBlock
                    {
                        Text = "≡",
                        FontSize = CategoryTabFontSize,
                        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    },
                };
            }

            var check = new CheckBox
            {
                Content = titles[key],
                IsChecked = entry.IsVisible,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                MinWidth = 0,
            };
            check.IsCheckedChanged += (_, _) => SetTabVisible(key, check.IsChecked == true);

            // 題名はチェック ボックスのラベルが 1 つだけ出す（別の TextBlock を並べると二重になる）。
            // 並べ替えを使わない場合はつまみを置かない
            var rowGrid = new Grid { ColumnSpacing = 4 };
            if (grip is not null)
            {
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            }

            rowGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            Grid.SetColumn(check, grip is not null ? 1 : 0);
            rowGrid.Children.Add(check);

            var row = new Border
            {
                Height = SettingsRowHeight,
                Background = Brushes.Transparent,
                Child = rowGrid,
            };
            rows.Children.Add(row);

            if (grip is null)
            {
                continue;
            }

            Grid.SetColumn(grip, 0);
            Grid.SetColumn(check, 1);
            rowGrid.Children.Insert(0, grip);
            grip.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(grip).Properties.IsLeftButtonPressed)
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
                e.Pointer.Capture(grip);
                e.Handled = true;
            };
            grip.PointerMoved += (_, e) =>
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

                // 行を別の親へ付け替えるとキャプチャが外れる（PointerCaptureLost が届く）。
                // その間はドラッグの状態を解除せず、付け替えた後でキャプチャを取り直す
                reordering = true;
                try
                {
                    rows.Children.RemoveAt(dragIndex);
                    rows.Children.Insert(target, draggedRow);
                }
                finally
                {
                    reordering = false;
                }

                dragIndex = target;
                e.Pointer.Capture(grip);
            };
            grip.PointerReleased += (_, e) =>
            {
                if (dragIndex < 0)
                {
                    return;
                }

                var moved = dragging;
                dragIndex = -1;
                dragging = false;
                e.Pointer.Capture(null);
                row.Opacity = 1;
                e.Handled = true;
                if (moved)
                {
                    ApplyTabOrder(order);
                }
            };
            grip.PointerCaptureLost += (_, _) =>
            {
                if (reordering)
                {
                    return;
                }

                dragIndex = -1;
                dragging = false;
                row.Opacity = 1;
            };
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
                Logger.LogSettingChanged("TabSettings", before.ToString(), after.ToString());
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

        RefreshOpenList();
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

        Logger.LogSettingChanged("TabSettings", before.ToString(), after.ToString());
        _changingOwnTabSettings = true;
        try
        {
            SetRawTabSettings(next);
        }
        finally
        {
            _changingOwnTabSettings = false;
        }

        RefreshOpenList();
    }

    /// <summary>タブとタブの間の余白（DIP）。</summary>
    private const double TabSpacing = ColorSelectorMetrics.TabSpacing;

    /// <summary>タブ 1 つ分の最小幅（DIP。 文言が読める下限）。</summary>
    internal const double MinTabWidth = ColorSelectorMetrics.MinTabWidth;

    /// <summary>標準タブの題名（タブの最低幅を決める）。</summary>
    private static readonly string[] s_standardTabTitles = ["代表", "色名", "テーマ", "Picker"];

    /// <summary>標準タブの題名のうち最も広い幅（すべてのタブの最低幅）。</summary>
    private static readonly Lazy<double> s_standardTabMinWidth =
        new(static () => s_standardTabTitles.Max(MeasureTabTitle));

    /// <summary>タブの最低幅（標準タブの最大幅と共通の下限の大きい方）を取得する。</summary>
    private static double TabMinimumWidth => Math.Max(ColorSelectorMetrics.MinTabWidth, s_standardTabMinWidth.Value);

    /// <summary>タブの題名に必要な幅（DIP）を求める。</summary>
    /// <param name="title">題名。</param>
    /// <returns>幅（DIP。 余白と枠を含む）。</returns>
    private static double MeasureTabTitle(string title)
    {
        var formatted = new FormattedText(
            title,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default),
            CategoryTabFontSize,
            Brushes.Black);
        return Math.Ceiling(formatted.WidthIncludingTrailingWhitespace)
            + s_categoryTabPadding.Left + s_categoryTabPadding.Right
            + TabChromeWidth;
    }

    /// <summary>タブの枠線と内側の余白の幅（DIP）。</summary>
    private const double TabChromeWidth = 8;

    /// <summary>一覧（フライアウト）の幅を求める。</summary>
    /// <param name="tabs">開くタブ。</param>
    /// <returns>幅（DIP）。 枠（入力欄）・タブの行・一覧の内容のうち最も広いもの（カラーピッカー専用幅を含めない。 上限なし）。</returns>
    /// <remarks>
    /// <b>タブの行も幅に含める</b>: 含めないと、タブの行だけが広がって一覧（とスクロール バー）が
    /// 途中で切れる。<br/>
    /// <b>格子 8 列分を下限にする</b>: WinUI 3 版・MewUI 版と同じ下限（<see cref="ColorSelectorMetrics.MinPopupSwatchColumns"/> ×
    /// <see cref="SwatchCellSize"/> = 256 DIP）を下回らない（行ごとの並びが 8 列でも幅が縮まない）。<br/>
    /// <b>幅は固定しない</b>: タブの数・題名・一覧の内容に追随する。 親ウィンドウより大きい一覧も出せるよう、上限を設けない。
    /// </remarks>
    internal double ResolveFlyoutWidth(IReadOnlyList<ColorSelectorTabSpec> tabs)
    {
        var width = ColorSelectorLayoutMath.CalculateSwatchGridWidth(ColorSelectorMetrics.MinPopupSwatchColumns);
        if (ColorSelectorLayoutMath.ShouldShowTabStrip(tabs.Count, ShowTabTitles))
        {
            width = Math.Max(width, ColorSelectorLayoutMath.ResolveTabStripWidth(tabs, MeasureTabTitle, TabMinimumWidth, ColorSelectorMetrics.TabSpacing, SettingsTrailingWidth));
        }

        foreach (var tab in tabs)
        {
            if (tab.IsPicker)
            {
                continue;
            }

            width = tab.IsList
                ? Math.Max(width, MeasureWidestRow(tab.Items) + ListChromeWidth)
                : Math.Max(width, ColorSelectorLayoutMath.CalculateSwatchGridWidth(tab.GridColumns));
        }

        return width;
    }

    /// <summary>タブの中身を作る（一覧・格子・カラーピッカー）。</summary>
    /// <param name="tab">タブの定義。</param>
    /// <param name="flyout">閉じる対象のポップアップ。</param>
    /// <param name="width">一覧の幅（DIP。 スクロール バーが右端へ来るようにそろえる）。</param>
    /// <returns>タブの中身。</returns>
    private Control CreateTabView(ColorSelectorTabSpec tab, Flyout flyout, double width)
    {
        if (tab.IsPicker)
        {
            return new Panel();
        }

        return tab.IsList
            ? CreateColorList(tab, flyout, width)
            : CreateSwatchGrid(tab, flyout, width);
    }

    /// <summary>色名付きの一覧（縦に並べてスクロールする）を作る。</summary>
    /// <param name="tab">タブの定義。</param>
    /// <param name="flyout">閉じる対象のポップアップ。</param>
    /// <param name="width">一覧の幅（DIP）。</param>
    /// <returns>一覧。</returns>
    /// <remarks>
    /// <b>幅をそろえる</b>: 一覧を内容の幅のまま置くと、スクロール バーがフライアウトの途中に出る
    /// （タブの行だけが広いとき）。 一覧はフライアウトの幅いっぱいにする。
    /// </remarks>
    private Control CreateColorList(ColorSelectorTabSpec tab, Flyout flyout, double width)
    {
        var list = new ListBox
        {
            ItemTemplate = (IDataTemplate?)Resources["ColorEntryTemplate"],
            MaxHeight = ListMaxHeight,
            Width = width,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            ItemsSource = tab.Items,
        };
        list.SelectionChanged += (_, _) =>
        {
            if (_suppressListSelection)
            {
                return;
            }

            if (list.SelectedItem is ColorSelectorItem item)
            {
                ApplyItem(item, flyout);
            }
        };
        SelectCurrent(list, tab.Items, SelectedColor);

        return list;
    }

    /// <summary>一覧の選択を現在の色（不透明度を含むカラーコード）へ合わせる。</summary>
    /// <param name="list">対象の一覧。</param>
    /// <param name="items">一覧に並べる項目。</param>
    /// <param name="color">現在の色。</param>
    /// <remarks>選択の書き込みで通知が届いても、利用者の選択として扱わない（<see cref="_suppressListSelection"/>）。</remarks>
    private void SelectCurrent(ListBox list, IReadOnlyList<ColorSelectorItem> items, string? color)
    {
        _suppressListSelection = true;
        try
        {
            for (var i = 0; i < items.Count; i++)
            {
                if (ColorSelectorPresenter.IsSameColor(items[i].Value, color))
                {
                    list.SelectedIndex = i;
                    return;
                }
            }

            list.SelectedIndex = -1;
        }
        finally
        {
            _suppressListSelection = false;
        }
    }

    /// <summary>開いている一覧の選択状態を現在の色へ合わせる。</summary>
    /// <param name="color">現在の色。</param>
    private void UpdateOpenListSelection(string? color)
    {
        if (_flyout?.Content is not Control root)
        {
            return;
        }

        foreach (var list in root.GetVisualDescendants().OfType<ListBox>())
        {
            if (list.ItemsSource is IReadOnlyList<ColorSelectorItem> items)
            {
                SelectCurrent(list, items, color);
            }
        }

        foreach (var button in root.GetVisualDescendants().OfType<Button>())
        {
            if (button.Tag is ColorSelectorItem item)
            {
                ApplySwatchSelection(button, item, color);
            }
        }
    }

    /// <summary>色の四角だけを指定した列数に並べた格子を作る（スクロールせずに選べる）。</summary>
    /// <param name="tab">タブの定義。</param>
    /// <param name="flyout">閉じる対象のポップアップ。</param>
    /// <param name="width">フライアウトの中身の幅（DIP）。 列数が多くてもこの幅を超えない。</param>
    /// <returns>格子。</returns>
    /// <remarks>
    /// <b>列数は上限ではなく目安</b>である: 指定した列数がフライアウトの幅を超えるときは、収まる列数へ詰める
    /// （格子が広がるとフライアウトに横スクロール バーが出る）。
    /// </remarks>
    private Control CreateSwatchGrid(ColorSelectorTabSpec tab, Flyout flyout, double width)
    {
        var columns = Math.Max(1, tab.GridColumns);
        var gridWidth = Math.Min(SwatchCellSize * columns, width);
        if (tab.HasRows)
        {
            var rows = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Vertical,
                Width = gridWidth,
            };
            foreach (var rowItems in tab.GridRows)
            {
                var row = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal };
                foreach (var item in rowItems)
                {
                    row.Children.Add(CreateSwatch(item, flyout));
                }

                rows.Children.Add(row);
            }

            return rows;
        }

        var grid = new WrapPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            ItemWidth = SwatchCellSize,
            ItemHeight = SwatchCellSize,
            Width = gridWidth,
        };

        foreach (var item in tab.Items)
        {
            grid.Children.Add(CreateSwatch(item, flyout));
        }

        return grid;
    }

    /// <summary>格子の 1 マス（色の四角）を作る。</summary>
    /// <param name="item">並べる色。</param>
    /// <param name="flyout">閉じる対象のポップアップ。</param>
    /// <returns>色の四角を入れたボタン（名前はツールチップで示す）。</returns>
    private Control CreateSwatch(ColorSelectorItem item, Flyout flyout)
    {
        IBrush brush = ColorString.TryParse(item.Value, out var parsed, out _)
            ? new SolidColorBrush(Avalonia.Media.Color.FromArgb(parsed.A, parsed.R, parsed.G, parsed.B))
            : Brushes.Transparent;

        var button = new Button
        {
            Width = SwatchCellSize,
            Height = SwatchCellSize,
            Padding = new Thickness(2),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Content = new Border
            {
                Width = 20,
                Height = 20,
                CornerRadius = new CornerRadius(3),
                BorderBrush = new SolidColorBrush(Avalonia.Media.Color.FromArgb(64, 128, 128, 128)),
                BorderThickness = new Thickness(1),
                Background = brush,
            },
        };
        ToolTip.SetTip(button, item.ToolTipText);
        button.Tag = item;
        ApplySwatchSelection(button, item, SelectedColor);
        button.Click += (_, _) => ApplyItem(item, flyout);
        return button;
    }

    /// <summary>格子の 1 マスを選択状態の外観にする。</summary>
    /// <param name="button">対象のボタン。</param>
    /// <param name="item">並べる色。</param>
    /// <param name="color">現在の色。</param>
    /// <remarks>現在の色と同じカラーコード（不透明度を含む）のとき、アクセント色の太い枠で囲む。</remarks>
    private static void ApplySwatchSelection(Button button, ColorSelectorItem item, string? color)
    {
        var selected = ColorSelectorPresenter.IsSameColor(item.Value, color);
        button.BorderThickness = selected ? new Thickness(2) : new Thickness(0);
        button.BorderBrush = selected
            ? ResolveAccentBrush() ?? new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD7))
            : Brushes.Transparent;
    }

    /// <summary>選んだ色を反映して一覧を閉じる。</summary>
    /// <param name="item">選んだ色。</param>
    /// <param name="flyout">閉じるポップアップ。</param>
    private void ApplyItem(ColorSelectorItem item, Flyout flyout)
    {
        var plan = ColorSelectorPresenter.PlanItemSelection(item);

        // テーマの色は識別子を覚える（明暗・アクセントの変更へ追随させる）。 色名・カスタムは値だけを写す
        SetCurrentValue(SelectedThemeColorProperty, plan.ThemeKey);
        SelectedColor = plan.Value ?? item.Value;
        UpdateTextAndToolTip(SelectedColor);
        flyout.Hide();
        if (plan.RaiseApplied)
        {
            RaiseColorApplied();
        }
    }

    /// <summary><see cref="SelectedColorChanged"/> を発生させる。</summary>
    private void RaiseSelectedColorChanged() => SelectedColorChanged?.Invoke(this, EventArgs.Empty);

    /// <summary><see cref="ColorApplied"/> を発生させる。</summary>
    private void RaiseColorApplied() => ColorApplied?.Invoke(this, EventArgs.Empty);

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
    /// <remarks>設定タブには非表示のタブも並べるため、絞り込む前のタブをここでそろえる。</remarks>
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
            ColorSortMode)];
    /// <summary>行のうち最も広いものの幅（実寸）を測る。</summary>
    /// <param name="entries">測る項目。</param>
    /// <returns>最も広い行の幅（DIP）。 測れない場合は 0。</returns>
    /// <remarks>一覧の項目テンプレートと同じ要素を作って測る（見積もりだと文字の実寸とずれる）。</remarks>
    private double MeasureWidestRow(IEnumerable<ColorSelectorItem> entries)
    {
        if (Resources["ColorEntryTemplate"] is not IDataTemplate template)
        {
            return 0;
        }

        var widest = 0.0;
        foreach (var entry in entries)
        {
            if (template.Build(entry) is not Control row)
            {
                continue;
            }

            row.Measure(Size.Infinity);
            widest = Math.Max(widest, row.DesiredSize.Width);
        }

        return widest;
    }

    /// <summary>一覧に並べる項目を作る（テーマの色を先頭へ置く）。</summary>
    /// <returns>表示名と適用値の組。</returns>
    /// <remarks>
    /// <b>テーマの色は開くたびに解決する</b>: 明暗の切替やアクセント色の変更に追随させるため、値を作り置きしない<br/>
    /// （一覧は開くたびに作り直される）。 解決できない色（地色が透明など）は並べない。
    /// </remarks>
    internal List<ColorSelectorItem> CreateItems()
    {
        var themeItems = new List<ColorSelectorItem>();
        if (ShowThemeColors)
        {
            AddThemeColors(this, themeItems);
        }

        return [.. ColorSelectorPresenter.CreateItems(themeItems, ColorSortMode)];
    }
    /// <summary>テーマの色（識別子と、そのときの色を解決する関数）。 並び順がそのまま一覧の順序になる。</summary>
    /// <remarks>
    /// <b>識別子と解決を 1 箇所に置く</b>: 一覧の表示と <see cref="SelectedThemeColor"/> の解決が同じ出所になり、<br/>
    /// 表を 2 つ持って食い違うことがない（<see cref="ThemeColorKeys"/> も本表から作る）。
    /// </remarks>
    private static readonly (string Key, Func<ColorSelectorControl, IBrush?> Resolve)[] s_extraThemeColors =
    [
        // AvaloniaUI にしか無い色
        ("三次テキスト", static control => control.ResolveThemeBrush("SystemControlForegroundBaseMediumLowBrush")),
        ("アクセント（より淡）", static control => control.ResolveThemeBrush("SystemAccentColorLight2")),
        ("アクセント（より濃）", static control => control.ResolveThemeBrush("SystemAccentColorDark2")),
        ("リンク", static control => control.ResolveThemeBrush("SystemControlHyperlinkTextBrush")),
        ("領域", static control => control.ResolveThemeBrush("SystemRegionBrush")),
        ("グレーの文字", static control => control.ResolveThemeBrush("SystemControlForegroundChromeGrayBrush")),
        ("入力中の背景", static control => control.ResolveThemeBrush("TextControlBackgroundPointerOver")),
        ("枠線（ホバー）", static control => control.ResolveThemeBrush("TextControlBorderBrushPointerOver")),
    ];

    /// <summary>テーマの色の識別子の一覧を取得する（<see cref="SelectedThemeColor"/> へ設定できる値）。</summary>
    /// <value>この UI が並べるテーマの色の識別子（並びは一覧と同じ）。</value>
    /// <remarks>
    /// <b>利用側は本値を保存すればテーマに追随できる</b>: 色そのもの（<c>#AARRGGBB</c>）を保存すると明暗の切替に追随できない。<br/>
    /// 設定画面の選択肢を作るときにも使える（実際に並ぶのは解決できた色だけである）。
    /// </remarks>
    public static IReadOnlyList<string> ThemeColorKeys { get; } = (string[])[.. ColorSelectorThemeColors.CommonKeys, .. s_extraThemeColors.Select(static entry => entry.Key)];

    /// <summary>一覧の先頭へ並べるテーマの色を追加する（AvaloniaUI のテーマの色をすべて並べる）。</summary>
    /// <param name="control">色を解決する対象（テーマの資源を自分のテーマで解決する）。</param>
    /// <param name="items">追加先。</param>
    /// <remarks>
    /// <b>並び順は 3 UI で共通</b>: 意味の対応する色は同じ名前・同じ順にし、その UI にしか無い色を後ろへ足す<br/>
    /// （UI を替えても同じ名前の色を選べる）。<br/>
    /// <b>値は開くたびに解決する</b>: 明暗の切替とアクセント色の変更に追随させる（資源はテーマごとに値が変わる）。<br/>
    /// <b>解決できない色は並べない</b>: Fluent テーマに無い資源や透過の色を空欄で出さない。
    /// </remarks>
    private static void AddThemeColors(ColorSelectorControl control, List<ColorSelectorItem> items)
        => items.AddRange(ColorSelectorThemeColors.CreateItems(ResolveThemeColors(control)));

    /// <summary>テーマから解決した色（共通の色 → AvaloniaUI にしか無い色）を取得する。</summary>
    /// <param name="control">色を解決する対象（テーマの資源を自分のテーマで解決する）。</param>
    /// <returns>解決できた色だけの並び。</returns>
    private static IReadOnlyList<ColorSelectorThemeColor> ResolveThemeColors(ColorSelectorControl control)
    {
        var colors = new List<ColorSelectorThemeColor>();
        foreach (var key in ColorSelectorThemeColors.CommonKeys)
        {
            if (ToHexOrNull(ResolveCommonThemeBrush(control, key)) is { } hex)
            {
                colors.Add(new ColorSelectorThemeColor(key, hex));
            }
        }

        foreach (var (key, resolve) in s_extraThemeColors)
        {
            if (ToHexOrNull(resolve(control)) is { } hex)
            {
                colors.Add(new ColorSelectorThemeColor(key, hex));
            }
        }

        return colors;
    }

    /// <summary>3 UI で共通の意味を持つテーマの色を、Avalonia の資源から解決する。</summary>
    /// <param name="control">色を解決する対象。</param>
    /// <param name="key">テーマの色の識別子。</param>
    /// <returns>テーマが決めたブラシ。 解決できない場合は null。</returns>
    private static IBrush? ResolveCommonThemeBrush(ColorSelectorControl control, string key) => key switch
    {
        "背景" => TopLevel.GetTopLevel(control)?.Background,
        "レイヤー" => control.ResolveThemeBrush("SystemControlBackgroundAltHighBrush"),
        "カード" => control.ResolveThemeBrush("SystemControlBackgroundChromeMediumLowBrush"),
        "コントロールの背景" => control.ResolveThemeBrush("TextControlBackground"),
        "コントロールの枠線" => control.ResolveThemeBrush("TextControlBorderBrush"),
        "区切り線" => control.ResolveThemeBrush("SystemControlForegroundBaseLowBrush"),
        "文字" => control.ResolveThemeBrush("SystemControlForegroundBaseHighBrush") ?? control.Foreground,
        "副次テキスト" => control.ResolveThemeBrush("SystemControlForegroundBaseMediumBrush"),
        "無効の文字" => control.ResolveThemeBrush("SystemControlDisabledBaseMediumLowBrush"),
        "無効の背景" => control.ResolveThemeBrush("SystemControlBackgroundBaseLowBrush"),
        "アクセント" => ResolveAccentBrush(),
        "アクセント（淡）" => control.ResolveThemeBrush("SystemAccentColorLight1"),
        "アクセント（濃）" => control.ResolveThemeBrush("SystemAccentColorDark1"),
        "アクセント文字" => control.ResolveThemeBrush("SystemControlForegroundAccentBrush"),
        "アクセント上の文字" => control.ResolveThemeBrush("SystemControlForegroundChromeWhiteBrush"),
        "選択の背景" => control.ResolveThemeBrush("SystemControlHighlightListAccentLowBrush"),
        "ホバーの背景" => control.ResolveThemeBrush("SystemControlBackgroundListLowBrush"),
        "押下の背景" => control.ResolveThemeBrush("SystemControlBackgroundListMediumBrush"),
        "フォーカス" => control.ResolveThemeBrush("TextControlBorderBrushFocused"),
        "エラー" => control.ResolveThemeBrush("SystemControlErrorTextForegroundBrush"),
        _ => null,
    };

    /// <summary>ブラシを保存値（<c>#AARRGGBB</c>）にする（透過・NULL は項目にしない）。</summary>
    /// <param name="brush">テーマが決めたブラシ。</param>
    /// <returns><c>#AARRGGBB</c> 形式の文字列。 項目にできない場合は <see langword="null"/>。</returns>
    private static string? ToHexOrNull(IBrush? brush)
        => brush is ISolidColorBrush { Color.A: > 0 } solid
            ? ColorString.ToArgbHex(System.Drawing.Color.FromArgb(solid.Color.A, solid.Color.R, solid.Color.G, solid.Color.B))
            : null;
    /// <summary>テーマの資源をブラシとして取得する。</summary>
    /// <param name="key">資源のキー（Fluent テーマの色の資源）。</param>
    /// <returns>ブラシ。 取得できない場合は null。</returns>
    /// <remarks>
    /// 資源の値は明暗で切り替わるため、実際のテーマ（<see cref="StyledElement.ActualThemeVariant"/>）で解決する<br/>
    /// （一覧を開くたびに解決するので、テーマを切り替えたあとの一覧は新しい値になる）。
    /// </remarks>
    private IBrush? ResolveThemeBrush(string key)
        => this.TryFindResource(key, out var value)
            ? value switch
            {
                IBrush brush => brush,
                Color color => new SolidColorBrush(color),
                _ => null,
            }
            : null;

    /// <summary>テーマのアクセント色を取得する。</summary>
    /// <returns>アクセント色のブラシ。 取得できない場合は null。</returns>
    /// <remarks>資源の名前はテーマごとに異なるため、名前で引かずにプラットフォームが解決した値を読む。</remarks>
    private static IBrush? ResolveAccentBrush()
        => Application.Current?.PlatformSettings?.GetColorValues().AccentColor1 is { } accent
            ? new SolidColorBrush(accent)
            : null;

    // ====================================================================
    // 検証状態
    // ====================================================================

    /// <summary>バリデーション状態を更新し、エラー時に枠線を強調する。</summary>
    /// <param name="color">検証対象の色。</param>
    /// <remarks>テスト（EsUtil.Ui.AvaloniaUI.ColorSelector.Tests）が全分岐を検証するため internal 公開する。</remarks>
    internal void UpdateValidationStatus(string color)
        => UpdateValidationStatusCore(color, ColorValidation.IsValid(color));

    /// <summary>バリデーション状態を更新する。</summary>
    /// <param name="color">検証対象の色。</param>
    /// <param name="isValid">検証済みの結果。</param>
    internal void UpdateValidationStatusCore(string color, bool isValid)
    {
        var state = ColorValidation.Determine(color, isValid);
        HasValidationError = state.HasError;
        ValidationErrorMessage = state.Message;
        UpdateBorderValidationVisual();
    }

    /// <summary>検証エラーの強調を枠線へ反映する。</summary>
    /// <remarks>
    /// <b>Avalonia の標準の方法に対応する</b>: 検証エラーは <c>:error</c> 疑似クラスで表す<br/>
    /// （<c>DataValidationErrors</c> と同じ疑似クラスであり、利用側のテーマ・スタイルが <c>Border:error</c> で装飾できる）。<br/>
    /// <b>強調の可否は <see cref="HighlightBorderOnError"/> が決める</b>: false の間は疑似クラスも付けない<br/>
    /// （既定は無効。 有効にすると同梱のスタイルが枠線を赤にする）。
    /// </remarks>
    private void UpdateBorderValidationVisual()
    {
        var hasError = HighlightBorderOnError && HasValidationError;
        ((IPseudoClasses)_combo.Classes).Set(":error", hasError);
        if (hasError)
        {
            _combo.BorderBrush = Brushes.Red;
        }
        else
        {
            _combo.ClearValue(TemplatedControl.BorderBrushProperty);
        }
    }
}
