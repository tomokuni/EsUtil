using EsUtil.Feature.ColorSelector;
using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native.Win;
using EsUtil.Platform.Core.Palette;
using EsUtil.Ui.WinUI3.ColorSelector.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Input;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.WinUI3.ColorSelector;

/// <summary>色を選ぶコントロール（色名の入力・一覧からの選択・カラーピッカー）。</summary>
/// <remarks>
/// <b>1 つの入力欄に見せる</b>: 入力欄と展開ボタンは標準の <see cref="ComboBox"/>（編集可）をそのまま使い、
/// 自前の枠・▼・… を作らない。 展開ボタンを押すと標準の一覧の代わりにタブ付きの <see cref="Popup"/> を出す。<br/>
/// <b>入力欄は「■ + 色名」で見せる</b>: 標準のコンボボックスは文字しか出せないため、現在色の四角を入力欄の左へ
/// 重ね、文字はその右から始める（文字は上下の中央にそろえる）。 四角は無効な入力の間は隠す。<br/>
/// <b>規則の所有者はコアである</b>: 受理する入力（色名・16 進・<c>+{n}%</c>）、色名の表、保存値（<c>#AARRGGBB</c>）と
/// 画面表示（<c>{色}+{不透明度%}</c>）、並び順、入力の妥当性は
/// <see cref="EsUtil.Platform.Core.Palette"/>（<see cref="ColorString"/> / <see cref="ColorEntry"/> /
/// <see cref="ColorValidation"/>）が単一所有する。 本クラスは WinUI の要素の組み立てと、入力と状態の同期だけを行う。<br/>
/// <b>Native AOT の制約</b>: 一覧へは <c>Items.Add</c> で 1 件ずつ渡す（<c>ItemsSource</c> へ managed コレクションを
/// 渡すと AOT で <c>E_INVALIDARG</c> になる）。<br/>
/// <b>一覧はタブで切り替える</b>: 標準タブは「代表 → 色名 → テーマ → Picker」、カスタム タブは標準タブの後ろへ複数追加できる。
/// カスタム タブは色名付きの一覧と、列数を指定した格子（■ だけ）を選べる。 カラーピッカーは一覧とは別のポップアップへ表示する。<br/>
/// <br/>
/// **公開 API 一覧**:<br/>
/// - 値: <see cref="SelectedColor"/> / <see cref="ColorSortMode"/> / <see cref="TextFormat"/> /
///   <see cref="SelectedThemeColor"/> / <see cref="ThemeColorKeys"/> / <see cref="TryResolveThemeColor"/><br/>
/// - 一覧の構成: <see cref="ShowThemeColors"/> / <see cref="ShowRepresentativeTab"/> / <see cref="RepresentativeViewMode"/> /
///   <see cref="NamedViewMode"/> / <see cref="ShowCustomTabs"/> / <see cref="ShowThemeColorTab"/> /
///   <see cref="ShowNamedColorTab"/> / <see cref="ShowPickerTab"/> / <see cref="ShowTabTitles"/> / <see cref="CustomTabs"/><br/>
/// - 検証: <see cref="HasValidationError"/> / <see cref="ValidationErrorMessage"/> / <see cref="HighlightBorderOnError"/><br/>
/// - 外観（入力欄の文字サイズ）: <see cref="TextFontSize"/><br/>
/// - イベント: <see cref="ColorApplied"/>（同じ色を選び直したときも発生する） / <see cref="SelectedColorChanged"/><br/>
/// - ログ: <see cref="Logger"/> / <see cref="LogPrefix"/>
/// </remarks>
public sealed partial class ColorSelectorControl : UserControl
{
    // ====================================================================
    // 定数（公開 → internal → private）
    // ====================================================================

    /// <summary>色の四角の一辺（DIP。 格子のセル）。</summary>
    internal const double SwatchCellSize = ColorSelectorMetrics.SwatchCellSize;

    /// <summary>タブ題名の左右の余白（DIP）。</summary>
    private const double CategoryTabHorizontalPadding = ColorSelectorMetrics.CategoryTabHorizontalPadding;

    /// <summary>タブとタブの間の余白（DIP）。</summary>
    private const double TabSpacing = 4;

    /// <summary>一覧の最大の高さ（DIP）。</summary>
    private const double ListMaxHeight = 360;

    /// <summary>仮想化する色名一覧の1行の高さ（DIP）。</summary>
    private const double ColorRowHeight = 32;

    /// <summary>格子に並べる色の四角の一辺（DIP。 セルの中へ余白を取って置く）。</summary>
    private const double SwatchSize = 20;

    /// <summary>カラーピッカーの幅（DIP）。</summary>
    /// <remarks>
    /// <b>中身の実寸に合わせる</b>: WinUI 3 の <c>ColorPicker</c> は固定幅の格子で描くため、
    /// これより広くすると**右側に余白が残り**（380 DIP では 68 DIP、344 DIP でも 32 DIP）、
    /// 狭くすると成分の入力欄が見切れます。
    /// 実測値（<c>DesiredSize.Width</c>）が 312 DIP です。
    /// </remarks>
    private const double PickerWidth = 312;

    /// <summary>入力欄の左に出す現在色の四角の一辺（DIP）。</summary>
    private const double CurrentColorSwatchSize = 12;

    /// <summary>現在色の四角の左の余白（DIP）。</summary>
    private const double CurrentColorSwatchMargin = 7;

    /// <summary>現在色の四角と文字の間の余白（DIP）。</summary>
    private const double CurrentColorSwatchGap = 5;

    /// <summary>入力欄の文字を右へ寄せる幅（DIP。 四角の分だけ空ける）。</summary>
    /// <remarks>AvaloniaUI 版・MewUI 版と同じ値である（「■ + 色名」の見た目を 3 UI で揃える）。</remarks>
    internal const double TextLeftIndent = CurrentColorSwatchMargin + CurrentColorSwatchSize + CurrentColorSwatchGap;

    /// <summary>リスト表示の行の左余白（DIP）。</summary>
    internal const double ListRowLeftPadding = 8;

    /// <summary>標準コンボボックスの右端（矢印）とみなす幅（DIP）。</summary>
    private const double ToggleAreaWidth = 34;

    /// <summary>標準テンプレートの展開操作領域（<c>DropDownOverlay</c>）の要素。</summary>
    private FrameworkElement? _dropDownOverlay;

    /// <summary>色の四角の枠線の色（半透明の灰色。 明色・暗色のどちらのテーマでも見える）。</summary>
    private static readonly Windows.UI.Color s_swatchBorderColor =
        Windows.UI.Color.FromArgb(0x40, 0x80, 0x80, 0x80);

    /// <summary>テーマの色（識別子と、そのときの色を解決する関数）。 並び順がそのまま一覧の順序になる。</summary>
    /// <remarks>
    /// <b>識別子と解決を 1 箇所に置く</b>: 一覧の表示と <see cref="SelectedThemeColor"/> の解決が同じ出所になり、<br/>
    /// 表を 2 つ持って食い違うことがない（<see cref="ThemeColorKeys"/> も本表から作る）。
    /// </remarks>
    private static readonly (string Key, Func<ColorSelectorControl, Brush?> Resolve)[] s_extraThemeColors =
    [
        // WinUI 3 にしか無い色
        ("三次テキスト", static control => control.ResolveThemeBrush("TextFillColorTertiaryBrush")),
        ("成功", static control => control.ResolveThemeBrush("SystemFillColorSuccessBrush")),
        ("注意", static control => control.ResolveThemeBrush("SystemFillColorCautionBrush")),
        ("成功の背景", static control => control.ResolveThemeBrush("SystemFillColorSuccessBackgroundBrush")),
        ("注意の背景", static control => control.ResolveThemeBrush("SystemFillColorCautionBackgroundBrush")),
        ("危険の背景", static control => control.ResolveThemeBrush("SystemFillColorCriticalBackgroundBrush")),
        ("スモーク", static control => control.ResolveThemeBrush("SmokeFillColorDefaultBrush")),
        ("強調の枠線", static control => control.ResolveThemeBrush("ControlStrongStrokeColorDefaultBrush")),
        ("サーフェスの枠線", static control => control.ResolveThemeBrush("SurfaceStrokeColorDefaultBrush")),
        ("アクセント（より淡）", static control => control.ResolveThemeBrush("SystemAccentColorLight2")),
        ("アクセント（より濃）", static control => control.ResolveThemeBrush("SystemAccentColorDark2")),
        ("アプリの背景（濃）", static control => control.ResolveThemeBrush("SolidBackgroundFillColorBaseAltBrush")),
    ];

    // ====================================================================
    // フィールド
    // ====================================================================

    /// <summary>入力欄を兼ねるコンボボックス（標準の要素をそのまま使う）。</summary>
    private readonly ComboBox _combo = new()
    {
        IsEditable = true,
        IsTextSearchEnabled = false,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
    };

    /// <summary>入力欄の左へ重ねる現在色の四角（「■ + 色名」に見せる）。</summary>
    /// <remarks>押下は通す（入力欄の操作を妨げない）。 色は <see cref="UpdateCurrentColorSwatch"/> が塗る。</remarks>
    private readonly Border _currentColorSwatch = new()
    {
        Width = CurrentColorSwatchSize,
        Height = CurrentColorSwatchSize,
        CornerRadius = new CornerRadius(2),
        BorderBrush = new SolidColorBrush(s_swatchBorderColor),
        BorderThickness = new Thickness(1),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(CurrentColorSwatchMargin, 0, 0, 0),
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed,
    };

    /// <summary>再利用する一覧のポップアップ。</summary>
    private readonly PopupHost _listPopup;

    /// <summary>再利用するカラーピッカーのポップアップ。</summary>
    private PopupHost? _pickerPopup;

    /// <summary>再利用するカラーピッカーの内容。</summary>
    private ColorPicker? _pickerControl;

    /// <summary>保存値をピッカーへ同期している間かどうか。</summary>
    private bool _updatingPickerColor;

    /// <summary>色の変更ログを抑止している間かどうか（ピッカーの操作中）。</summary>
    private bool _suppressColorLog;

    /// <summary>一覧の中身（リスト・格子）の選択状態を現在の色へ合わせる処理。</summary>
    private readonly List<Action> _selectionUpdaters = new();

    /// <summary>ピッカーを開いた時点の保存値（閉じたときに 1 回だけ記録する）。</summary>
    private string? _pickerLogStartColor;

    /// <summary>代表色タブの表示モード。</summary>
    private ColorSelectorViewMode _representativeViewMode = ColorSelectorViewMode.SwatchGrid;

    /// <summary>色名タブの表示モード。</summary>
    private ColorSelectorViewMode _namedViewMode = ColorSelectorViewMode.List;

    /// <summary>テーマの色を一覧へ並べるかどうか。</summary>
    private bool _showThemeColors = true;

    /// <summary>カスタムタブを一覧へ表示するかどうか。</summary>
    private bool _showCustomTabs = true;

    /// <summary>代表色タブを一覧へ表示するかどうか。</summary>
    private bool _showRepresentativeTab = true;

    /// <summary>テーマカラータブを一覧へ表示するかどうか。</summary>
    private bool _showThemeColorTab = true;

    /// <summary>色名タブを一覧へ表示するかどうか。</summary>
    private bool _showNamedColorTab = true;

    /// <summary>Pickerタブを一覧へ表示するかどうか。</summary>
    private bool _showPickerTab = true;

    /// <summary>タブの題名を表示するかどうか。</summary>
    private bool _showTabTitles = true;

    /// <summary>利用者が追加したカスタムタブ。</summary>
    private IReadOnlyList<ColorSelectorCustomTab> _customTabs = [];

    /// <summary>カラーピッカーのポップアップが開いているかを取得する（テストおよび内部配線用）。</summary>
    internal bool IsPickerOpen => _pickerPopup?.IsOpen == true;

    /// <summary>一覧のポップアップが開いているかを取得する（テストおよび内部配線用）。</summary>
    internal bool IsListOpen => _listPopup.IsOpen;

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

    /// <summary>一覧を作り直すために閉じている間かどうか（閉じた通知で設定タブの表示を解除しないため）。</summary>
    private bool _refreshingOpenList;

    /// <summary>設定タブを表示しているかどうかを取得する（テストおよび内部配線用）。</summary>
    internal bool IsSettingsOpen => _settingsOpen;

    /// <summary>利用者のタブ設定の実効値を取得する（テストからの検証用）。</summary>
    internal ColorSelectorTabSettings TabSettings => _tabSettings;

    /// <summary>タブの行の右端に置く設定（歯車）ボタンの幅（DIP）。</summary>
    private const double SettingsButtonWidth = ColorSelectorMetrics.TabSettingsButtonWidth;

    /// <summary>設定タブの 1 行の高さ（DIP）。</summary>
    private const double SettingsRowHeight = 26;

    /// <summary>設定タブの行と行の間の余白（DIP）。</summary>
    private const double SettingsRowSpacing = 2;

    /// <summary>設定タブで行の並び替えを始める移動量（DIP）。</summary>
    private const double SettingsDragThreshold = 4;

    /// <summary>入力と状態の往復でイベントが循環するのを防ぐ。</summary>
    private bool _applying;

    /// <summary>コンボボックスの内部の入力欄（編集中の文字を受け取る）。</summary>
    private TextBox? _editableBox;

    /// <summary>標準の一覧を閉じている最中かどうか。</summary>
    private bool _suppressDropDown;

    /// <summary>一覧の表示を待っているかどうか。</summary>
    private bool _showPending;

    /// <summary>テーマ辞書を平坦化したキャッシュ。</summary>
    private Dictionary<string, Brush?>? _themeBrushCache;

    /// <summary>テーマ辞書のキャッシュを作ったテーマ。</summary>
    private ElementTheme _themeBrushCacheTheme;

    /// <summary>テーマ辞書のキャッシュを作ったときのアクセント色。</summary>
    private Windows.UI.Color _themeBrushCacheAccent;

    /// <summary>入力欄へ表示のために書いた文字（この文字の通知は利用者の入力として扱わない）。</summary>
    /// <remarks>
    /// TextBox の <c>Text</c> は編集欄へ遅れて伝わるため、<see cref="_applying"/> の間だけでは
    /// プログラムからの変更を弾けない。 表示した文字と同じ通知は入力として扱わない。
    /// </remarks>
    private string? _displayText;

    /// <summary>内部ロガー。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>ログの接頭辞。</summary>
    private string? _logPrefix;

    /// <summary>現在の色（保存値）。</summary>
    private string _selectedColor = "#FFFFFFFF";

    /// <summary>一覧の並び順。</summary>
    private ColorSortMode _colorSortMode = ColorSortMode.ByHue;

    /// <summary>入力欄の表記。</summary>
    private ColorTextFormat _textFormat = ColorTextFormat.NameWithAlpha;

    /// <summary>入力が無効なときに枠線を赤くするかどうか。</summary>
    private bool _highlightBorderOnError;

    /// <summary>選択中のテーマの色の識別子（例: <c>背景</c>）。 テーマの色でない場合は null。</summary>
    private string? _selectedThemeColor;

    /// <summary>選択中の色（保存値）が変わったときに発生する。</summary>
    public event EventHandler? SelectedColorChanged;

    /// <summary>一覧・カラーピッカーで色を確定したときに発生する。</summary>
    /// <remarks>
    /// <b>同じ色を選び直したときも発生する</b>: 文字単位で色が混ざった範囲を一律にそろえる用途では、
    /// <see cref="SelectedColorChanged"/>（同じ値では通知されない）だけでは足りない。<br/>
    /// 入力欄へ打ち込んだ場合は発生しない（確定はフォーカスを外したとき。 一覧とカラーピッカーの確定だけが対象）。
    /// </remarks>
    public event EventHandler? ColorApplied;

    /// <summary>コントロールを生成する。</summary>
    public ColorSelectorControl()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Center;

        // 入力はコンボボックスの編集欄で受ける。 標準の一覧は自前の一覧へ差し替える。
        _combo.Loaded += (_, _) => HookEditableText();
        _combo.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(OnComboKeyDown), true);
        _combo.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(OnComboPointerPressed), true);
        _combo.DropDownOpened += OnDropDownOpened;

        // テーマが変わったら、テーマの色を選んでいる間はその色を解決し直す
        _combo.ActualThemeChanged += (_, _) =>
        {
            ReapplyThemeColor();
            RefreshPopupPresenterStyles();
        };

        // 標準のコンボボックスは文字しか出せないため、文字の上へ現在色の四角を重ねて「■ + 色名」に見せる
        // （文字はコード側で四角の右から始める）
        var inputArea = new Grid();
        inputArea.Children.Add(_combo);
        inputArea.Children.Add(_currentColorSwatch);
        Content = inputArea;

        _listPopup = CreateListPopupShell();
        _listPopup.Popup.Closed += (_, _) =>
        {
            // 作り直しのための Hide では閉じた状態にしない（Closed が遅れて届くことがあり、
            // 設定タブを開いたまま再表示した直後に届くと、次の操作で通常のタブが開いてしまう）
            if (!_refreshingOpenList && !_listPopup.IsOpen)
            {
                _settingsOpen = false;
            }
        };
        _ = RegisterPropertyChangedCallback(FrameworkElement.TagProperty, (_, _) => OnTagPropertyChanged());

        // 入力欄の文字を四角の右から始める（内側の入力欄は、テンプレートができた時点でもう一度空ける）
        ApplyComboLayout();

        ApplyColor(_selectedColor, raiseChanged: false);
    }

    /// <summary>展開ボタンの押下を先行して受け、ネイティブの一覧を開かずに自前の一覧を開閉する。</summary>
    /// <param name="sender">イベント送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    /// <remarks>
    /// <b>開くのは展開ボタンとキーボードの展開キーだけ</b>: 入力欄の本文は文字を入力する領域であり、
    /// 押しただけで一覧を開くと、入力のたびに一覧が出て邪魔になる（実測）。 本文の押下は標準の入力へ渡す。
    /// </remarks>
    private void OnComboPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!ColorSelectorLayoutMath.IsInToggleArea(e.GetCurrentPoint(_combo).Position.X, _combo.ActualWidth, ResolveToggleWidth()))
        {
            return;
        }

        // 直後に届くネイティブの展開通知は捨てる（自前の一覧を二重に開閉しない）
        _suppressDropDown = true;
        _combo.IsDropDownOpen = false;
        e.Handled = true;
        OpenListDeferred(toggle: true);
    }

    /// <summary>展開ボタンの操作領域の幅（DIP）を、実際のテンプレートから求める。</summary>
    private double ResolveToggleWidth()
        => ColorSelectorLayoutMath.ResolveToggleWidth(_dropDownOverlay?.ActualWidth ?? 0, _dropDownOverlay?.Margin.Right ?? 0, ToggleAreaWidth);

    /// <summary>標準の一覧を開いたときに閉じて、自前のタブ付きポップアップへ差し替える。</summary>
    private void OnDropDownOpened(object? sender, object e)
    {
        if (_suppressDropDown)
        {
            _suppressDropDown = false;
            return;
        }

        _combo.IsDropDownOpen = false;
        OpenListDeferred(toggle: false);
    }

    /// <summary>クリック処理が終わってから一覧を開く（同じクリックで閉じられないようにする）。</summary>
    /// <param name="toggle">開いていれば閉じるかどうか。 false は開くだけで、開いていればそのままにする。</param>
    private void OpenListDeferred(bool toggle)
    {
        if (_showPending)
        {
            return;
        }

        _showPending = true;
        if (_combo.DispatcherQueue?.TryEnqueue(
            Microsoft.UI.Dispatching.DispatcherQueuePriority.Normal,
            () =>
            {
                _showPending = false;
                if (toggle)
                {
                    ToggleList();
                }
                else
                {
                    ShowListPopup();
                }
            }) != true)
        {
            _showPending = false;
            if (toggle)
            {
                ToggleList();
            }
            else
            {
                ShowListPopup();
            }
        }
    }

    /// <summary>標準の展開キーでネイティブの一覧ではなくタブ付きのポップアップを開く。</summary>
    private void OnComboKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != Windows.System.VirtualKey.F4)
        {
            return;
        }

        e.Handled = true;
        _combo.IsDropDownOpen = false;
        ToggleList();
    }

    /// <summary>コンボボックスのテンプレートから編集欄を探し、文字の通知と余白を登録する。</summary>
    private void HookEditableText()
    {
        if (_editableBox is not null)
        {
            return;
        }

        _editableBox = FindEditableTextBox(_combo);
        if (_editableBox is null)
        {
            return;
        }

        _dropDownOverlay = FindDescendant(_combo, "DropDownOverlay");
        ApplyComboLayout();
        _editableBox.TextChanged += OnTextChanged;
        _editableBox.LostFocus += OnTextLostFocus;

        _applying = true;
        try
        {
            var text = _combo.Text;
            if (!string.IsNullOrEmpty(text))
            {
                _combo.Text = string.Empty;
                _combo.Text = text;
            }

            UpdateInputText(_selectedColor);
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>指定した名前の要素を視覚ツリーから探す。</summary>
    /// <param name="root">探索するルート要素。</param>
    /// <param name="name">要素の名前。</param>
    /// <returns>見つかった要素。 見つからない場合は null。</returns>
    private static FrameworkElement? FindDescendant(DependencyObject root, string name)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement element && string.Equals(element.Name, name, StringComparison.Ordinal))
            {
                return element;
            }

            if (FindDescendant(child, name) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>コンボボックスのテンプレートから編集用TextBoxを再帰的に探す。</summary>
    /// <param name="root">探索するルート要素。</param>
    /// <returns>編集欄。見つからない場合は null。</returns>
    private static TextBox? FindEditableTextBox(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is TextBox box)
            {
                return box;
            }

            if (FindEditableTextBox(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    // ====================================================================
    // プロパティ
    // ====================================================================

    /// <summary>選択中の色（保存値）を取得または設定する。</summary>
    /// <value><c>#AARRGGBB</c>（アルファが先頭）の保存値。 色名や <c>+{n}%</c> を設定すると正規化される。</value>
    public string SelectedColor
    {
        get => _selectedColor;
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
            RefreshOpenList();
        }
    }

    /// <summary>一覧の先頭に UI のテーマの色を並べるかどうかを取得または設定する。</summary>
    /// <value>並べる場合は true（既定）。</value>
    /// <remarks>
    /// <b>値は UI のテーマから取る</b>: テーマの色は UI ごとに異なるため、コアの色名の表には含めない<br/>
    /// （一覧を作るたびに解決するため、明暗の切替とアクセント色の変更に追随する）。<br/>
    /// <b>並べない場合はコアの色名だけ</b>になる（一覧は開くたびに作るため、次の一覧から反映される）。
    /// </remarks>
    public bool ShowThemeColors
    {
        get => _showThemeColors;
        set
        {
            if (_showThemeColors == value)
            {
                return;
            }

            _showThemeColors = value;
            RefreshOpenList();
        }
    }

    /// <summary>一覧のカスタム タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>中身（<see cref="CustomTabs"/>）が空のときは表示しない（タブだけが出て一覧が空になるのを防ぐ）。</remarks>
    public bool ShowCustomTabs
    {
        get => _showCustomTabs;
        set
        {
            if (_showCustomTabs == value)
            {
                return;
            }

            _showCustomTabs = value;
            RefreshOpenList();
        }
    }

    /// <summary>一覧の「代表色」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    public bool ShowRepresentativeTab
    {
        get => _showRepresentativeTab;
        set
        {
            if (_showRepresentativeTab == value)
            {
                return;
            }

            _showRepresentativeTab = value;
            RefreshOpenList();
        }
    }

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

    /// <summary>一覧の「テーマカラー」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>テーマの色を使わないアプリでは隠せる（タブが 1 つになれば題名も隠せる）。</remarks>
    public bool ShowThemeColorTab
    {
        get => _showThemeColorTab;
        set
        {
            if (_showThemeColorTab == value)
            {
                return;
            }

            _showThemeColorTab = value;
            RefreshOpenList();
        }
    }

    /// <summary>一覧の「色名」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    public bool ShowNamedColorTab
    {
        get => _showNamedColorTab;
        set
        {
            if (_showNamedColorTab == value)
            {
                return;
            }

            _showNamedColorTab = value;
            RefreshOpenList();
        }
    }

    /// <summary>一覧の「Picker」タブを表示するかどうかを取得または設定する。</summary>
    /// <value>表示する場合は true（既定）。</value>
    /// <remarks>タブを開くと一覧を閉じ、カラーピッカー（<see cref="ColorPicker"/>）を別のポップアップへ表示する。</remarks>
    public bool ShowPickerTab
    {
        get => _showPickerTab;
        set
        {
            if (_showPickerTab == value)
            {
                return;
            }

            _showPickerTab = value;
            RefreshOpenList();
        }
    }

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
            if (_showTabTitles == value)
            {
                return;
            }

            _showTabTitles = value;
            RefreshOpenList();
        }
    }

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
            var next = value ?? [];
            if (ReferenceEquals(_customTabs, next))
            {
                return;
            }

            _customTabs = next;
            RefreshOpenList();
        }
    }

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

            _tabOrder = (string[])[.. next];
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
                ApplyColor(hex, raiseChanged: true);
            }
            else
            {
                ApplyColor(_selectedColor, raiseChanged: false);
            }
        }
    }

    /// <summary>入力欄の表記を取得または設定する。</summary>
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
    /// <value>文字サイズ。 未設定（<see cref="double.NaN"/>）の場合はテーマの既定値を使う。</value>
    public double TextFontSize
    {
        get => _combo.FontSize;
        set
        {
            if (double.IsNaN(value))
            {
                _combo.ClearValue(Control.FontSizeProperty);
            }
            else
            {
                _combo.FontSize = value;
            }
        }
    }

    /// <summary>入力が無効なときに枠線を赤くするかを取得または設定する。</summary>
    /// <value>true の場合は <see cref="HasValidationError"/> が true の間、入力欄の枠線を赤にする。 既定は false。</value>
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

    /// <summary>テーマの色の識別子の一覧を取得する（<see cref="SelectedThemeColor"/> へ設定できる値）。</summary>
    /// <value>この UI が並べるテーマの色の識別子（並びは一覧と同じ）。</value>
    /// <remarks>
    /// <b>利用側は本値を保存すればテーマに追随できる</b>: 色そのもの（<c>#AARRGGBB</c>）を保存すると明暗の切替に追随できない。<br/>
    /// 設定画面の選択肢を作るときにも使える（実際に並ぶのは解決できた色だけである）。
    /// </remarks>
    public static IReadOnlyList<string> ThemeColorKeys { get; } = (string[])[.. ColorSelectorThemeColors.CommonKeys, .. s_extraThemeColors.Select(static entry => entry.Key)];

    // ====================================================================
    // 一覧（タブの構成・ポップアップ）
    // ====================================================================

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
    /// <remarks>
    /// <b>実寸で測る</b>: 題名を省略しないため、実際の文字幅を使う。<br/>
    /// XAML ランタイムを使えない環境（テスト）では文字数からの近似へ切り替える。
    /// </remarks>
    private static double MeasureTabTitle(string title)
    {
        var textWidth = title.Length * CategoryTabFontSize * 0.6;
        try
        {
            var probe = new TextBlock
            {
                Text = title,
                FontSize = CategoryTabFontSize,
            };
            probe.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            textWidth = probe.DesiredSize.Width;
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            // XAML ランタイムを使えない環境では近似幅を使う。
        }
        catch (InvalidOperationException)
        {
            // XAML ランタイムを使えない環境では近似幅を使う。
        }

        return textWidth + CategoryTabHorizontalPadding;
    }

    /// <summary>一覧タブの中身のうち最も広いものの幅を測る（カラーピッカーの幅は含めない）。</summary>
    /// <param name="tabs">測るタブ。</param>
    /// <returns>最も広い中身の幅（DIP。 一覧は余白を含む）。</returns>
    /// <remarks>
    /// カラーピッカーは一覧とは別のポップアップへ開くため、一覧の幅へピッカー専用幅を含めない。<br/>
    /// 格子は列数とセルの大きさで決まるため、行を作らずに求める。
    /// </remarks>
    private static double MeasureWidestTabContent(IReadOnlyList<ColorSelectorTabSpec> tabs)
    {
        var widest = 0.0;
        foreach (var tab in tabs)
        {
            if (tab.IsPicker)
            {
                continue;
            }

            widest = Math.Max(
                widest,
                ColorSelectorLayoutMath.CalculateSwatchGridWidth(
                    tab.IsList ? ColorSelectorMetrics.MinPopupSwatchColumns : tab.GridColumns));
        }

        return widest;
    }

    /// <summary>利用者が付けた色名（カスタム タブの名前）を保存値へ解決する。</summary>
    /// <param name="text">入力された色名。</param>
    /// <returns>解決した保存値。 見つからない場合は <see langword="null"/>。</returns>
    private string? ResolveCustomNameValue(string? text)
        => ColorSelectorPresenter.ResolveCustomNameValue(text, CustomTabs);

    /// <summary>一覧に出すタブ（題名・識別子・■ の列数・並べる項目）を作る。</summary>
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

    /// <summary>一覧に並べる項目を作る（テーマの色を先頭へ置く）。</summary>
    /// <returns>表示名と適用値の組。</returns>
    /// <remarks>
    /// <b>テーマの色は開くたびに解決する</b>: 明暗の切替やアクセント色の変更に追随させるため、値を作り置きしない。<br/>
    /// 解決できない色（地色が無い等）は並べない。
    /// </remarks>
    internal List<ColorSelectorItem> CreateItems()
    {
        var themeItems = new List<ColorSelectorItem>();
        if (ShowThemeColors)
        {
            AddThemeColors(themeItems);
        }

        return [.. ColorSelectorPresenter.CreateItems(themeItems, _colorSortMode)];
    }
    /// <summary>一覧ポップアップの殻を作る。</summary>
    private PopupHost CreateListPopupShell()
    {
        var host = new PopupHost(null)
        {
            IsLightDismissEnabled = true,
        };
        ApplyPopupBorder(host);
        return host;
    }

    /// <summary>一覧の中身を初めて開く前に作る。</summary>
    private void PrepareListPopupContent()
    {
        if (_listPopup.Content is not null)
        {
            return;
        }

        var tabs = CreateTabs();
        if (tabs.Count == 0)
        {
            return;
        }

        if (tabs.Count == 1 && tabs[0].IsPicker)
        {
            return;
        }

        _listPopup.Content = CreateListPopupContent(_listPopup);
    }

    /// <summary>一覧ポップアップの中身を作る。</summary>
    /// <param name="hostPopup">中身を閉じる対象のポップアップ。</param>
    /// <returns>一覧の中身。表示できるタブが無い場合は null。</returns>
    private FrameworkElement? CreateListPopupContent(PopupHost hostPopup)
    {
        _selectionUpdaters.Clear();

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

        var showTabStrip = ColorSelectorLayoutMath.ShouldShowTabStrip(tabs.Count, ShowTabTitles);

        // 一覧の幅は**開く前に決める**（枠・タブの行・中身のうち最も広いもの）。
        // 決めずに置くとタブの行だけが広がり、スクロール バーがポップアップの途中に出る。 コントロールの幅は含めない。
        var width = ColorSelectorLayoutMath.ResolvePopupWidth(ActualWidth, showTabStrip, tabs, MeasureWidestTabContent(tabs), MeasureTabTitle, TabMinimumWidth, ColorSelectorMetrics.TabSpacing, SettingsTrailingWidth);

        // 表示中のタブへ一覧の幅を均等割りする（右端に設定の歯車ボタンを置く）
        var tabStrip = CreateTabStrip(tabs, width, out var settingsButton);
        var viewModeSegment = CreateViewModeSegment(out var listViewButton, out var swatchViewButton);
        var body = new Grid { MinWidth = width };
        var panel = new StackPanel { Spacing = 6 };

        var tabButtons = new List<ToggleButton>(tabs.Count);
        var slots = new List<Grid>(tabs.Count);

        // 設定タブ（歯車ボタンから開くタブ）の入れ物。 中身は表示するときに作る
        var settingsSlot = new Grid { Visibility = Visibility.Collapsed };
        body.Children.Add(settingsSlot);
        for (var i = 0; i < tabs.Count; i++)
        {
            var index = i;
            var button = CreateCategoryTab(tabs[i].Title);
            button.Click += (_, _) => ApplyTab(index);
            tabButtons.Add(button);
            Grid.SetColumn(button, i);
            tabStrip.Children.Add(button);

            // 中身はそのタブを開いたときに作る（開いていないカラーピッカーを生成しない）。
            // 入れ物だけを先に置き、タブごとの表示は入れ物の可視性で切り替える
            var slot = new Grid { Visibility = Visibility.Collapsed };
            slots.Add(slot);
            body.Children.Add(slot);
        }

        // タブの右端に設定の歯車ボタンを置く（表示しない場合は列も加えない）
        if (_showSettingsTab)
        {
            Grid.SetColumn(settingsButton, tabs.Count);
            tabStrip.Children.Add(settingsButton);
        }

        settingsButton.Click += (_, _) => ApplySettings();

        if (showTabStrip)
        {
            panel.Children.Add(tabStrip);
        }

        if (tabs.Any(static tab => tab.Key is "representative" or "named"
            || tab.Key.StartsWith("custom:", StringComparison.Ordinal)))
        {
            panel.Children.Add(viewModeSegment);
        }

        panel.Children.Add(body);

        listViewButton.Click += (_, _) => ApplyViewMode(ColorSelectorViewMode.List);
        swatchViewButton.Click += (_, _) => ApplyViewMode(ColorSelectorViewMode.SwatchGrid);

        if (_settingsOpen && _showSettingsTab)
        {
            ApplySettings();
        }
        else
        {
            var lastIndex = tabs.FindIndex(tab => string.Equals(tab.Key, _listTabKey, StringComparison.Ordinal));
            ApplyTab(lastIndex >= 0 ? lastIndex : 0);
        }

        return panel;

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
                slots[i].Visibility = Visibility.Collapsed;
            }

            settingsSlot.Children.Clear();
            settingsSlot.Children.Add(CreateSettingsView(availableTabs, width));
            settingsSlot.Visibility = Visibility.Visible;
            settingsButton.IsChecked = true;
            viewModeSegment.Visibility = Visibility.Collapsed;
        }

        void ApplyTab(int index)
        {
            _settingsOpen = false;
            settingsButton.IsChecked = false;
            settingsSlot.Visibility = Visibility.Collapsed;

            if (tabs[index].IsPicker)
            {
                var representative = tabs.FindIndex(static tab => !tab.IsPicker);
                if (representative >= 0)
                {
                    ApplyTab(representative);
                }

                hostPopup.Hide();
                OpenPicker();
                return;
            }

            _listTabKey = tabs[index].Key;

            // 初めて開いたタブだけ中身を作る（2 回目以降は作り直さない）
            if (slots[index].Children.Count == 0)
            {
                slots[index].Children.Add(CreateTabView(tabs[index], hostPopup, width));
            }

            for (var i = 0; i < tabButtons.Count; i++)
            {
                tabButtons[i].IsChecked = i == index;
                slots[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
            }

            var showViewModeSegment = tabs[index].Key is "representative" or "named"
                || tabs[index].Key.StartsWith("custom:", StringComparison.Ordinal);
            viewModeSegment.Visibility = showViewModeSegment ? Visibility.Visible : Visibility.Collapsed;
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

        void ApplyViewMode(ColorSelectorViewMode mode)
        {
            if (string.Equals(_listTabKey, "representative", StringComparison.Ordinal))
            {
                _representativeViewMode = mode;
            }
            else if (string.Equals(_listTabKey, "named", StringComparison.Ordinal))
            {
                _namedViewMode = mode;
            }
            else if (_listTabKey?.StartsWith("custom:", StringComparison.Ordinal) != true)
            {
                return;
            }

            listViewButton.IsChecked = mode == ColorSelectorViewMode.List;
            swatchViewButton.IsChecked = mode == ColorSelectorViewMode.SwatchGrid;

            var index = tabs.FindIndex(tab => string.Equals(tab.Key, _listTabKey, StringComparison.Ordinal));
            if (index < 0)
            {
                return;
            }

            slots[index].Children.Clear();
            tabs[index] = ColorSelectorPresenter.ResolveTabForViewMode(tabs[index], mode);
            slots[index].Children.Add(CreateTabView(tabs[index], hostPopup, width));
        }
    }

    /// <summary>タブの中身を作る（一覧・格子・カラーピッカー）。</summary>
    /// <param name="tab">タブの定義。</param>
    /// <param name="hostPopup">閉じる対象のポップアップ。</param>
    /// <param name="width">一覧の幅（DIP。 スクロール バーが右端へ来るようにそろえる）。</param>
    /// <returns>タブの中身。</returns>
    private FrameworkElement CreateTabView(ColorSelectorTabSpec tab, PopupHost hostPopup, double width)
        => tab.IsPicker
            ? new Grid()
            : tab.IsList
                ? CreateColorList(tab, hostPopup, width)
                : CreateSwatchGrid(tab, hostPopup);

    /// <summary>色名付きの一覧（縦に並べてスクロールする）を作る。</summary>
    /// <param name="tab">タブの定義。</param>
    /// <param name="hostPopup">閉じる対象のポップアップ。</param>
    /// <param name="width">一覧の幅（DIP）。</param>
    /// <returns>一覧。</returns>
    /// <remarks>
    /// <b>幅をそろえる</b>: 一覧を内容の幅のまま置くと、スクロール バーがポップアップの途中に出る
    /// （タブの行だけが広いとき）。 一覧はポップアップの幅いっぱいにする。
    /// </remarks>
    private FrameworkElement CreateColorList(ColorSelectorTabSpec tab, PopupHost hostPopup, double width)
    {
        var canvas = new Canvas
        {
            Width = width,
            Height = tab.Items.Count * ColorRowHeight,
        };
        var scrollViewer = new ScrollViewer
        {
            MaxHeight = ListMaxHeight,
            Width = width,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = canvas,
        };
        var visibleRows = new Dictionary<int, Button>();

        void UpdateVisibleRows()
        {
            if (tab.Items.Count == 0)
            {
                return;
            }

            var visibleHeight = Math.Min(ListMaxHeight, scrollViewer.ActualHeight > 0
                ? scrollViewer.ActualHeight
                : ListMaxHeight);
            var (first, last) = ColorSelectorLayoutMath.ResolveVisibleRowRange(
                tab.Items.Count,
                scrollViewer.VerticalOffset,
                ColorRowHeight,
                visibleHeight);

            foreach (var index in visibleRows.Keys.Where(index => index < first || index > last).ToArray())
            {
                canvas.Children.Remove(visibleRows[index]);
                visibleRows.Remove(index);
            }

            for (var index = first; index <= last; index++)
            {
                if (visibleRows.ContainsKey(index))
                {
                    continue;
                }

                var item = tab.Items[index];
                var row = new Button
                {
                    Width = width,
                    Height = ColorRowHeight,
                    Padding = new Thickness(ListRowLeftPadding, 0, 10, 0),
                    BorderThickness = new Thickness(0),
                    Background = new SolidColorBrush(Colors.Transparent),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    VerticalContentAlignment = VerticalAlignment.Center,
                    Content = CreateColorRow(item),
                };
                Canvas.SetLeft(row, 0);
                Canvas.SetTop(row, index * ColorRowHeight);
                ToolTipService.SetToolTip(row, item.ToolTipText);
                ApplyRowSelection(row, item);
                row.Click += (_, _) => ApplyItem(item, hostPopup);
                canvas.Children.Add(row);
                visibleRows[index] = row;
            }
        }

        scrollViewer.ViewChanged += (_, _) => UpdateVisibleRows();
        scrollViewer.Loaded += (_, _) => UpdateVisibleRows();
        UpdateVisibleRows();
        _selectionUpdaters.Add(() =>
        {
            foreach (var (index, row) in visibleRows)
            {
                ApplyRowSelection(row, tab.Items[index]);
            }
        });
        return scrollViewer;
    }

    /// <summary>一覧の 1 行（色の四角 + 色名）を作る。</summary>
    /// <param name="entry">並べる色。</param>
    /// <returns>作った行。</returns>
    private static StackPanel CreateColorRow(ColorSelectorItem entry)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
        };
        row.Children.Add(CreateColorSquare(entry, 14, new CornerRadius(2)));
        row.Children.Add(new TextBlock { Text = entry.Label, VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    /// <summary>色の四角だけを並べた格子を作る（スクロールせずに選べる）。</summary>
    /// <param name="tab">タブの定義。</param>
    /// <param name="hostPopup">閉じる対象のポップアップ。</param>
    /// <returns>格子。</returns>
    /// <remarks>
    /// <b>行ごとに並べる</b>: 行ごとの指定があるとき（代表色・行指定のカスタム タブ）は、その行で改行し、
    /// 幅は最も長い行に合わせる。 行ごとの指定が無いときは <see cref="ColorSelectorTabSpec.Columns"/> 列で折り返す。
    /// 列数が 1 未満の場合は 1 列に並べる（0 は格子にしないタブのため実際には通らない）。
    /// </remarks>
    private FrameworkElement CreateSwatchGrid(ColorSelectorTabSpec tab, PopupHost hostPopup)
    {
        var columns = Math.Max(1, tab.GridColumns);
        var grid = new Grid
        {
            Width = ColorSelectorLayoutMath.CalculateSwatchGridWidth(columns),
            HorizontalAlignment = HorizontalAlignment.Left,
        };

        for (var column = 0; column < columns; column++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SwatchCellSize) });
        }

        var swatches = new List<(Button Button, ColorSelectorItem Item)>();
        var rows = tab.GridRows;
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(SwatchCellSize) });
            var row = rows[rowIndex];
            for (var column = 0; column < row.Count; column++)
            {
                var item = row[column];
                var button = CreateSwatch(item, hostPopup);
                swatches.Add((button, item));
                Grid.SetRow(button, rowIndex);
                Grid.SetColumn(button, column);
                grid.Children.Add(button);
            }
        }

        _selectionUpdaters.Add(() =>
        {
            foreach (var (button, item) in swatches)
            {
                ApplySwatchSelection(button, item);
            }
        });
        return grid;
    }

    /// <summary>格子の 1 マス（色の四角）を作る。</summary>
    /// <param name="item">並べる色。</param>
    /// <param name="hostPopup">閉じる対象のポップアップ。</param>
    /// <returns>色の四角を入れたボタン（名前はツールチップで示す）。</returns>
    private Button CreateSwatch(ColorSelectorItem item, PopupHost hostPopup)
    {
        var button = new Button
        {
            Width = SwatchCellSize,
            Height = SwatchCellSize,
            Padding = new Thickness(2),
            BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Colors.Transparent),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = CreateColorSquare(item, SwatchSize, new CornerRadius(3)),
        };
        ToolTipService.SetToolTip(button, item.ToolTipText);
        ApplySwatchSelection(button, item);
        button.Click += (_, _) => ApplyItem(item, hostPopup);
        return button;
    }

    /// <summary>色の四角（枠線付き）を作る。</summary>
    /// <param name="item">色の出所（<see cref="ColorSelectorItem.Value"/> を解釈する）。</param>
    /// <param name="size">一辺（DIP）。</param>
    /// <param name="cornerRadius">角の丸み。</param>
    /// <returns>色を塗った四角。</returns>
    private static Border CreateColorSquare(ColorSelectorItem item, double size, CornerRadius cornerRadius)
        => new()
        {
            Width = size,
            Height = size,
            CornerRadius = cornerRadius,
            BorderBrush = new SolidColorBrush(s_swatchBorderColor),
            BorderThickness = new Thickness(1),
            Background = new SolidColorBrush(
                ColorString.TryParse(item.Value, out var color, out _) ? ToWinUIColor(color) : Colors.Transparent),
        };

    /// <summary>選んだ色を反映して一覧を閉じる。</summary>
    /// <param name="item">選んだ色。</param>
    /// <param name="hostPopup">閉じるポップアップ。</param>
    private void ApplyItem(ColorSelectorItem item, PopupHost hostPopup)
    {
        ApplyPlan(ColorSelectorPresenter.PlanItemSelection(item));
        hostPopup.Hide();
    }

    /// <summary>適用の計画どおりに色を反映し、確定の通知を出す。</summary>
    /// <param name="plan">適用の計画。</param>
    /// <remarks>テーマの色は識別子を覚える（明暗・アクセントの変更へ追随させる）。 色名・カスタムは値だけを写す。</remarks>
    private void ApplyPlan(ColorSelectorApplyPlan plan)
    {
        _selectedThemeColor = plan.ThemeKey;
        ApplyColor(plan.Value, raiseChanged: true);
        if (plan.RaiseApplied)
        {
            RaiseColorApplied();
        }
    }

    /// <summary>カラーピッカーをリアルタイム反映で別ポップアップの中身として作る。</summary>
    /// <returns>カラーピッカー。</returns>
    /// <remarks>
    /// <b>一覧とは別のポップアップで開く</b>: タブを選ぶと一覧を閉じ、ピッカーだけを別のポップアップへ表示する。<br/>
    /// タブを作り直すたびに新しい <see cref="ColorPicker"/> を作る（要素を別の親へ移せないため）。
    /// </remarks>
    private FrameworkElement CreatePickerContent()
    {
        _log.LogOpenPicker(_selectedColor);

        var picker = new ColorPicker
        {
            IsAlphaEnabled = true,
            ColorSpectrumShape = ColorSpectrumShape.Box,
            IsColorChannelTextInputVisible = true,
            IsAlphaTextInputVisible = true,
        };
        _pickerControl = picker;
        if (ColorString.TryParse(_selectedColor, out var color, out _))
        {
            picker.Color = ToWinUIColor(color);
        }

        picker.ColorChanged += (_, _) =>
        {
            if (_updatingPickerColor)
            {
                return;
            }

            var selected = picker.Color;
            var value = ColorString.ToArgbHex(
                DrawingColor.FromArgb(selected.A, selected.R, selected.G, selected.B));

            // 変更のたびに記録すると多すぎるため、記録はピッカーを閉じたときの 1 回だけにする
            _suppressColorLog = true;
            try
            {
                ApplyPlan(ColorSelectorPresenter.PlanPickerRealtimeSelection(value));
            }
            finally
            {
                _suppressColorLog = false;
            }
        };

        var body = new StackPanel { Spacing = 8, Width = PickerWidth };
        body.Children.Add(picker);
        return body;
    }


    /// <summary>設定タブ（タブの表示と並び順の設定）の中身を作る。</summary>
    /// <param name="availableTabs">利用可能なタブ（非表示のタブも含む。 題名の出所）。</param>
    /// <param name="width">一覧の幅（DIP）。</param>
    /// <returns>設定タブの中身（タブごとのチェック ボックスとドラッグのつまみを並べたもの）。</returns>
    /// <remarks>
    /// <b>行の並びがそのままタブの並び順になる</b>: 非表示のタブも並びに残るため、隠したタブの位置も保たれる。<br/>
    /// <b>ドラッグは行の左端のつまみだけで始まる</b>: チェック ボックスや題名の操作と取り合わない。<br/>
    /// <b>並び順はドラッグを離したときに確定する</b>: 移動中は行を入れ替えて見せ、離したときにタブの行を作り直す。<br/>
    /// <b>行の付け替えでポインターのキャプチャが外れる</b>: 付け替えの間はドラッグを終えず、付け替えた後でキャプチャを取り直す。
    /// </remarks>
    private FrameworkElement CreateSettingsView(IReadOnlyList<ColorSelectorTabSpec> availableTabs, double width)
    {
        var titles = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var tab in availableTabs)
        {
            titles.TryAdd(tab.Key, tab.Title);
        }

        var rows = new StackPanel
        {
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
                    Background = new SolidColorBrush(Colors.Transparent),
                    Padding = new Thickness(4, 0, 4, 0),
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
                Content = titles[key],
                FontSize = CategoryTabFontSize,
                MinWidth = 0,
                VerticalAlignment = VerticalAlignment.Center,
            };
            check.Click += (_, _) => SetTabVisible(key, check.IsChecked == true);

            // 題名はチェック ボックスのラベルが 1 つだけ出す（別の TextBlock を並べると二重になる）。
            // 並べ替えを使わない場合はつまみを置かない
            var rowContent = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4,
            };
            if (grip is not null)
            {
                rowContent.Children.Add(grip);
            }

            rowContent.Children.Add(check);

            var row = new Border
            {
                Height = SettingsRowHeight,
                Background = new SolidColorBrush(Colors.Transparent),
                Child = rowContent,
            };
            rows.Children.Add(row);

            if (grip is null)
            {
                continue;
            }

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
                startY = e.GetCurrentPoint(rows).Position.Y;
                dragging = false;
                grip.CapturePointer(e.Pointer);
                e.Handled = true;
            };
            grip.PointerMoved += (_, e) =>
            {
                if (dragIndex < 0 || draggedRow is null)
                {
                    return;
                }

                var y = e.GetCurrentPoint(rows).Position.Y;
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

                // 行を別の位置へ付け替えるとキャプチャが外れる（PointerCaptureLost が届く）。
                // 付け替えの間はドラッグを終えず、付け替えた後でキャプチャを取り直す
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
                grip.CapturePointer(e.Pointer);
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
                grip.ReleasePointerCapture(e.Pointer);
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
    private void SetTabVisible(string key, bool isVisible)
    {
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

        RefreshOpenList();
    }

    /// <summary>設定タブの行の並び順をタブの並び順へ反映し、一覧を作り直す（設定タブを表示したまま）。</summary>
    /// <param name="orderedKeys">並べ替え後のタブの識別子の並び。</param>
    private void ApplyTabOrder(IReadOnlyList<string> orderedKeys)
    {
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

        RefreshOpenList();
    }

    /// <summary>一覧のタブを切り替えるタブを作る。</summary>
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
        },
        Padding = new Thickness(4, 2, 4, 2),
        Height = CategoryTabHeight,
        MinHeight = CategoryTabHeight,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        HorizontalContentAlignment = HorizontalAlignment.Center,
    };

    /// <summary>タブの高さ（DIP。 他の UI と同じサイズ感にそろえる）。</summary>
    private const double CategoryTabHeight = 22;

    /// <summary>タブの行を作る（表示幅へ均等割りし、右端に設定の歯車ボタンを置く）。</summary>
    /// <param name="tabs">並べるタブ。</param>
    /// <param name="width">一覧の幅（DIP）。</param>
    /// <param name="settingsButton">右端に置いた設定（歯車）ボタン。</param>
    /// <returns>タブの行。</returns>
    /// <remarks>
    /// <b>表示中のタブだけを均等割りする</b>: 非表示タブを含めず、残りの幅へ配分する。<br/>
    /// <b>歯車ボタンの幅はタブへ配らない</b>: 右端に固定の幅で置く。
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
            strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(widths[i], GridUnitType.Pixel) });
        }

        settingsButton = CreateSettingsButton();
        if (_showSettingsTab)
        {
            strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SettingsButtonWidth, GridUnitType.Pixel) });
        }

        return strip;
    }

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
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
            Padding = new Thickness(0),
            Width = SettingsButtonWidth,
            MinWidth = SettingsButtonWidth,
            Height = CategoryTabHeight,
            MinHeight = CategoryTabHeight,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            IsChecked = false,
        };
        ToolTipService.SetToolTip(button, "タブの表示と並び順");
        return button;
    }

    /// <summary>リストと色の四角の格子を切り替えるセグメントを作る。</summary>
    private static Grid CreateViewModeSegment(out ToggleButton listButton, out ToggleButton swatchButton)
    {
        listButton = new ToggleButton
        {
            Width = ViewModeButtonWidth,
            MinWidth = ViewModeButtonWidth,
            Height = ViewModeButtonHeight,
            MinHeight = ViewModeButtonHeight,
            Content = new TextBlock
            {
                Text = "リスト表示",
                FontSize = CategoryTabFontSize,
                HorizontalAlignment = HorizontalAlignment.Center,
            },
            Padding = new Thickness(4, 2, 4, 2),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        swatchButton = new ToggleButton
        {
            Width = ViewModeButtonWidth,
            MinWidth = ViewModeButtonWidth,
            Height = ViewModeButtonHeight,
            MinHeight = ViewModeButtonHeight,
            Content = new TextBlock
            {
                Text = "タイル表示",
                FontSize = CategoryTabFontSize,
                HorizontalAlignment = HorizontalAlignment.Center,
            },
            Padding = new Thickness(4, 2, 4, 2),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        var segment = new Grid
        {
            ColumnSpacing = 2,
            Visibility = Visibility.Collapsed,
        };
        segment.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        segment.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(listButton, 0);
        Grid.SetColumn(swatchButton, 1);
        segment.Children.Add(listButton);
        segment.Children.Add(swatchButton);
        return segment;
    }

    /// <summary>タブの文言の文字サイズ（DIP。 5 つ並べても「テーマカラー」が収まる大きさ）。</summary>
    private const double CategoryTabFontSize = ColorSelectorMetrics.CategoryTabFontSize;

    /// <summary>リスト表示とタイル表示の切替ボタンの幅（DIP）。</summary>
    private const double ViewModeButtonWidth = 84;

    /// <summary>リスト表示とタイル表示の切替ボタンの高さ（DIP）。</summary>
    private const double ViewModeButtonHeight = 20;

    /// <summary>ポップアップへ標準コンボボックスのドロップダウンと同じ枠線・地色・角の丸みを適用する。</summary>
    /// <remarks>
    /// <b>標準の資源から取る</b>: 地色・枠線は標準のコンボボックスのドロップダウンと同じ資源
    /// （<c>ComboBoxDropDownBackground</c> / <c>ComboBoxDropDownBorderBrush</c>）を使う。
    /// 自前の色を置くと、明暗の切替でコンボボックスと食い違う。
    /// </remarks>
    private void ApplyPopupBorder(PopupHost host)
    {
        var background = ResolveThemeBrush("ComboBoxDropDownBackground")
            ?? ResolveThemeBrush("SolidBackgroundFillColorBaseBrush")
            ?? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 243, 243, 243));
        var borderBrush = ResolveThemeBrush("ComboBoxDropDownBorderBrush")
            ?? ResolveThemeBrush("SurfaceStrokeColorFlyoutBrush")
            ?? ResolveThemeBrush("ControlStrokeColorDefaultBrush")
            ?? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 104, 104, 104));

        host.Border.Background = background;
        host.Border.BorderBrush = borderBrush;
        host.Border.BorderThickness = new Thickness(PopupBorderThickness);
        host.Border.CornerRadius = new CornerRadius(PopupCornerRadius);
    }

    /// <summary>ポップアップの枠線の太さ（DIP。 標準の <c>ComboBoxDropdownBorderThickness</c> と同じ）。</summary>
    private const double PopupBorderThickness = 1;

    /// <summary>ポップアップの角の丸み（DIP。 標準の <c>OverlayCornerRadius</c> と同じ）。</summary>
    private const double PopupCornerRadius = 8;

    /// <summary>テーマの変更後にポップアップの枠線と地色を再適用する。</summary>
    private void RefreshPopupPresenterStyles()
    {
        ApplyPopupBorder(_listPopup);
        if (_pickerPopup is not null)
        {
            ApplyPopupBorder(_pickerPopup);
        }
    }

    // ====================================================================
    // 入力と状態の同期
    // ====================================================================

    /// <summary>タブ付きの一覧を開閉する（テストおよび内部配線用）。</summary>
    /// <remarks>開いている場合は閉じ、閉じている場合は開く。</remarks>
    internal void ToggleList()
    {
        if (_listPopup.IsOpen)
        {
            _listPopup.Hide();
            return;
        }

        ShowListPopup();
    }

    /// <summary>カラーピッカーを一覧とは別のポップアップへ開く。</summary>
    /// <remarks>一覧を閉じてから開き、リアルタイム反映する。 ピッカーを閉じても一覧は再表示しない。</remarks>
    internal void OpenPicker()
    {
        _listPopup.Hide();
        if (_pickerPopup is not null)
        {
            _pickerLogStartColor = _selectedColor;
            UpdatePickerColor();
            _pickerPopup.ShowAt(_combo);
            return;
        }

        OpenPickerDeferred();
    }

    /// <summary>一覧の閉鎖処理の後へカラーピッカーを開く。</summary>
    private void OpenPickerDeferred()
    {
        if (_pickerPopup is not null)
        {
            return;
        }

        var host = new PopupHost(CreatePickerContent())
        {
            IsLightDismissEnabled = true,
        };
        host.Border.Padding = new Thickness(8);
        ApplyPopupBorder(host);
        _pickerPopup = host;
        _pickerLogStartColor = _selectedColor;
        host.Popup.Closed += (_, _) => LogPickerClosed();
        host.ShowAt(_combo);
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
    }

    /// <summary>保存値を再利用中のカラーピッカーへ同期する。</summary>
    private void UpdatePickerColor()
    {
        if (_pickerControl is null || !ColorString.TryParse(_selectedColor, out var color, out _))
        {
            return;
        }

        _updatingPickerColor = true;
        try
        {
            _pickerControl.Color = ToWinUIColor(color);
        }
        finally
        {
            _updatingPickerColor = false;
        }
    }

    /// <summary>タブ付きの一覧を出す。</summary>
    private void ShowListPopup()
    {
        if (_listPopup.IsOpen)
        {
            return;
        }

        var tabs = CreateTabs();
        if (tabs.Count == 1 && tabs[0].IsPicker)
        {
            OpenPicker();
            return;
        }

        PrepareListPopupContent();
        UpdateSelectionInViews();

        _log.LogOpenList(_selectedColor);
        _listPopup.ShowAt(_combo);
    }

    /// <summary><c>Tag</c> が変わったときの処理（共有設定の購読を張り直し、一覧を作り直す）。</summary>
    private void OnTagPropertyChanged()
    {
        EnsureTabSettingsSubscription();
        RefreshOpenList();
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

        if (DispatcherQueue.HasThreadAccess)
        {
            RefreshOpenList();
        }
        else
        {
            _ = DispatcherQueue.TryEnqueue(RefreshOpenList);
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

    /// <summary>タブの表示設定を変えたときに一覧を作り直す（開いていれば開き直す）。</summary>
    /// <remarks>
    /// 中身は開いたときに一度だけ作り、開いていない間は保持する。 設定を変えたら保持を捨て、
    /// 次に開くときに作り直す（閉じたまま変えても古いタブが残らない）。
    /// </remarks>
    private void RefreshOpenList()
    {
        UpdateColorToolTip(_selectedColor);
        var wasOpen = _listPopup.IsOpen;

        // 設定タブの表示は作り直しの間も保つ（Closed が作り直しの後に遅れて届いても解除しない）
        _refreshingOpenList = true;
        try
        {
            if (wasOpen)
            {
                _listPopup.Hide();
            }

            _listPopup.Content = null;

            if (!wasOpen)
            {
                _settingsOpen = false;
                return;
            }

            _listPopup.Content = CreateListPopupContent(_listPopup);
            _listPopup.ShowAt(_combo);
        }
        finally
        {
            _refreshingOpenList = false;
        }
    }

    /// <summary>入力欄の文字を、現在色の四角の右から始まるように寄せる。</summary>
    /// <remarks>
    /// <b>標準のコンボボックスの余白を借りる</b>: 枠と文字はコンボボックスが描くため、文字の開始位置だけを
    /// 余白で動かす（見た目を似せて作り直さない）。 WinUI の入力欄はフォーカスの有無で描き方が変わるため、選択欄と編集欄の両方の左を空ける。<br/>
    /// 文字を打っても余白は保たれる（文字の入る領域が狭くなるだけ）。 文字は上下の中央にそろえる
    /// （テーマの既定は上寄せで、四角と高さがずれて見える）。
    /// </remarks>
    private void ApplyComboLayout()
    {
        var comboPadding = _combo.Padding;
        _combo.Padding = new Thickness(
            TextLeftIndent, comboPadding.Top, comboPadding.Right, comboPadding.Bottom);
        _combo.VerticalContentAlignment = VerticalAlignment.Center;

        if (_editableBox is null)
        {
            return;
        }

        var padding = _editableBox.Padding;
        _editableBox.Padding = new Thickness(
            TextLeftIndent, padding.Top, padding.Right, padding.Bottom);
        _editableBox.VerticalContentAlignment = VerticalAlignment.Center;
    }

    /// <summary>入力欄の左の四角を現在色で塗る（「■ + 色名」に見せる）。</summary>
    /// <param name="color">表示する色（保存値）。</param>
    /// <remarks>無効な入力の間は四角を隠す（前の色を出すと、その色が選ばれていると誤解される）。</remarks>
    private void UpdateCurrentColorSwatch(string? color)
    {
        if (!TryResolveCurrentColorSwatch(color, out var swatchColor))
        {
            _currentColorSwatch.Visibility = Visibility.Collapsed;
            return;
        }

        _currentColorSwatch.Background = new SolidColorBrush(ToWinUIColor(swatchColor));
        _currentColorSwatch.Visibility = Visibility.Visible;
    }

    /// <summary>入力欄の左の四角を表示するかを決め、塗る色を返す。</summary>
    /// <param name="color">表示する色（保存値）。</param>
    /// <param name="swatchColor">四角に塗る色（表示する場合のみ有効）。</param>
    /// <returns>四角を表示する場合は true。</returns>
    /// <remarks>
    /// <b>表示の可否を 1 箇所で決める</b>: 無効な入力（解析できない文字列）の間は隠す。<br/>
    /// XAML ランタイムを持たないテストからも検証できるよう、UI を持たない純粋関数にしている。
    /// </remarks>
    internal static bool TryResolveCurrentColorSwatch(string? color, out DrawingColor swatchColor)
        => ColorString.TryParse(color, out swatchColor, out _);

    /// <summary>編集欄の文字が変わったときに色を反映する。</summary>
    /// <param name="sender">送信元（編集欄）。</param>
    /// <param name="e">イベント引数。</param>
    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_applying)
        {
            return;
        }

        // 表示のために書いた文字は利用者の入力ではない（テーマの色の識別子を外さない）
        var text = ((TextBox)sender).Text;
        if (string.Equals(text, _displayText, StringComparison.Ordinal))
        {
            return;
        }

        _displayText = null;

        // 直接の入力はテーマの色の選択を解く
        _selectedThemeColor = null;
        _applying = true;
        try
        {
            SelectedColor = text;
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>編集欄からフォーカスが外れたとき、無効な入力を最後の有効値へ戻す。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">イベント引数。</param>
    private void OnTextLostFocus(object sender, RoutedEventArgs e)
    {
        // **入力中の文字を検証する**: 保存値（最後の有効値）を見ると常に有効になり、
        // 無効な入力を戻せない（実測）。
        var text = _editableBox?.Text ?? _combo.Text;
        var valid = ColorValidation.IsValid(text, ResolveCustomNameValue);
        _log.LogLostFocus(text, valid);
        if (ColorValidation.ShouldRecover(valid, hasLastValid: true))
        {
            ApplyColor(_selectedColor, raiseChanged: false);
        }
    }

    /// <summary>色を設定し、入力欄へ反映する。</summary>
    /// <param name="value">設定する色。</param>
    /// <param name="raiseChanged">変更イベントを発火する場合は true。</param>
    /// <remarks>
    /// <b>入力中の文字を打ち消さない</b>: 入力欄からの反映（<see cref="_applying"/> が true）では表示を書き戻さない。
    /// </remarks>
    private void ApplyColor(string? value, bool raiseChanged)
    {
        // **利用者が付けた色名も入力として受け付ける**: 入力欄にはその名前（例: 「黒」）が出るため、
        // 貼り付けたときに無効と表示されるのは矛盾する。 解決の規則は
        // コア（ColorString.TryParseWithAliases）が単一所有する。
        var normalized = ColorString.ToArgbHex(value, ResolveCustomNameValue);
        var state = ColorValidation.Determine(value, ColorValidation.IsValid(value, ResolveCustomNameValue));
        var updateText = !_applying;

        _applying = true;
        try
        {
            if (updateText)
            {
                UpdateInputText(normalized);
            }

            // 入力欄のツールチップは「カラーコード （表示色名+n%）」を出す
            UpdateColorToolTip(normalized);

            HasValidationError = state.HasError;
            ValidationErrorMessage = state.Message;
            UpdateBorderValidationVisual();

            // 入力欄の左の四角は入力のたびに追随させる（文字を打っている間も現在の色が分かる）
            UpdateCurrentColorSwatch(normalized);
        }
        finally
        {
            _applying = false;
        }

        if (!_suppressColorLog)
        {
            _log.LogSettingChanged(nameof(SelectedColor), _selectedColor, normalized);
        }
        // **無効な入力は保存値にしない**: 最後の有効値を残す（保存値まで無効な文字列にすると、
        // フォーカスを外したときに戻す先が無くなる。実測）。
        if (state.HasError)
        {
            return;
        }

        var changed = !string.Equals(_selectedColor, normalized, StringComparison.Ordinal);
        _selectedColor = normalized;

        // 一覧の選択状態も現在の色（不透明度を含むカラーコード）へ合わせる
        UpdateSelectionInViews();
        if (changed && raiseChanged)
        {
            RaiseSelectedColorChanged();
        }
    }

    /// <summary>入力欄のツールチップを現在の色へ合わせる。</summary>
    /// <param name="color">表示する色（保存値）、または正規化前の値。</param>
    private void UpdateColorToolTip(string? color)
    {
        var normalized = ColorString.ToArgbHex(color);
        ToolTipService.SetToolTip(_combo, ColorSelectorPresenter.FormatColorToolTip(normalized, CreateAvailableTabs()));
    }

    /// <summary>作成済みの一覧（リスト・格子）の選択状態を現在の色へ合わせる。</summary>
    private void UpdateSelectionInViews()
    {
        foreach (var update in _selectionUpdaters)
        {
            update();
        }
    }

    /// <summary>格子の 1 マスを選択状態の外観にする。</summary>
    /// <param name="button">対象のボタン。</param>
    /// <param name="item">並べる色。</param>
    /// <remarks>現在の色と同じカラーコード（不透明度を含む）のとき、アクセント色の太い枠と薄い地色で示す。</remarks>
    private void ApplySwatchSelection(Button button, ColorSelectorItem item)
    {
        var selected = ColorSelectorPresenter.IsSameColor(item.Value, _selectedColor);
        if (selected)
        {
            var accent = ResolveSelectionColor();
            button.BorderThickness = new Thickness(2);
            button.BorderBrush = new SolidColorBrush(accent);
            button.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0x24, accent.R, accent.G, accent.B));
        }
        else
        {
            button.BorderThickness = new Thickness(0);
            button.BorderBrush = new SolidColorBrush(Colors.Transparent);
            button.Background = new SolidColorBrush(Colors.Transparent);
        }
    }

    /// <summary>一覧の 1 行を選択状態の外観にする。</summary>
    /// <param name="row">対象の行。</param>
    /// <param name="item">並べる色。</param>
    private void ApplyRowSelection(Button row, ColorSelectorItem item)
    {
        var selected = ColorSelectorPresenter.IsSameColor(item.Value, _selectedColor);
        if (selected)
        {
            var accent = ResolveSelectionColor();
            row.BorderThickness = new Thickness(2);
            row.BorderBrush = new SolidColorBrush(accent);
            row.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0x24, accent.R, accent.G, accent.B));
        }
        else
        {
            row.BorderThickness = new Thickness(0);
            row.BorderBrush = new SolidColorBrush(Colors.Transparent);
            row.Background = new SolidColorBrush(Colors.Transparent);
        }
    }

    /// <summary>選択状態を示すアクセント色を取得する。</summary>
    /// <returns>アクセント色。 資源を解決できない場合は既定の青。</returns>
    private static Windows.UI.Color ResolveSelectionColor()
        => Application.Current?.Resources["SystemAccentColor"] is Windows.UI.Color accent
            ? accent
            : Windows.UI.Color.FromArgb(0xFF, 0x00, 0x78, 0xD7);

    /// <summary><see cref="SelectedColorChanged"/> を発生させる。</summary>
    private void RaiseSelectedColorChanged() => SelectedColorChanged?.Invoke(this, EventArgs.Empty);

    /// <summary><see cref="ColorApplied"/> を発生させる。</summary>
    /// <remarks>一覧・カラーピッカーで色を確定するたびに呼ぶ（同じ色を選び直したときも含む）。</remarks>
    private void RaiseColorApplied() => ColorApplied?.Invoke(this, EventArgs.Empty);

    /// <summary>入力欄へ色の表記を反映する。</summary>
    /// <param name="normalized">保存値（<c>#AARRGGBB</c>）。</param>
    /// <remarks>
    /// <b>カスタム タブの色名を優先する</b>: 利用者が付けた名前（例: 枠線の赤）で表示されるため、
    /// 色コードだけを見比べなくても意図した色かどうかが分かる。<br/>
    /// テーマの色を選んでいる間は識別子を出す（色を写すと、テーマに追随していることが分からない）。
    /// </remarks>
    private void UpdateInputText(string normalized)
    {
        var text = _selectedThemeColor is { } key
            ? ColorSelectorThemeColors.LabelPrefix + key
            : ColorSelectorPresenter.FormatDisplayText(normalized, _textFormat, CustomTabs);

        // この文字は表示のためだけのものとして覚える（編集欄からの遅れた通知を入力として扱わない）
        _displayText = text;
        _combo.Text = text;
        if (_editableBox is not null && !string.Equals(_editableBox.Text, text, StringComparison.Ordinal))
        {
            _editableBox.Text = text;
        }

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
            ApplyColor(hex, raiseChanged: true);
        }
        else
        {
            ApplyColor(_selectedColor, raiseChanged: false);
        }
    }

    /// <summary>検証エラーの強調を入力欄の枠線へ反映する。</summary>
    /// <remarks>強調しない間はテーマの枠線へ戻す（既定の見た目を保つ）。</remarks>
    private void UpdateBorderValidationVisual()
    {
        if (_highlightBorderOnError && HasValidationError)
        {
            _combo.BorderBrush = new SolidColorBrush(Colors.Red);
        }
        else
        {
            _combo.ClearValue(Control.BorderBrushProperty);
        }
    }

    // ====================================================================
    // テーマの色
    // ====================================================================

    /// <summary>一覧の先頭へ並べるテーマの色を追加する（WinUI 3 のテーマの色をすべて並べる）。</summary>
    /// <param name="items">追加先。</param>
    /// <remarks>
    /// <b>並び順は 3 UI で共通</b>: 意味の対応する色は同じ名前・同じ順にし、その UI にしか無い色を後ろへ足す<br/>
    /// （UI を替えても同じ名前の色を選べる）。<br/>
    /// <b>値は開くたびに解決する</b>: 明暗の切替とアクセント色の変更に追随させる。<br/>
    /// <b>解決できない色は並べない</b>（テーマに無い資源や透過の色を空欄で出さない）。
    /// </remarks>
    private void AddThemeColors(List<ColorSelectorItem> items)
        => items.AddRange(ColorSelectorThemeColors.CreateItems(ResolveThemeColors()));

    /// <summary>テーマから解決した色（共通の色 → WinUI 3 にしか無い色）を取得する。</summary>
    /// <returns>解決できた色だけの並び。</returns>
    private IReadOnlyList<ColorSelectorThemeColor> ResolveThemeColors()
    {
        var colors = new List<ColorSelectorThemeColor>();
        foreach (var key in ColorSelectorThemeColors.CommonKeys)
        {
            if (ToHexOrNull(ResolveCommonThemeBrush(key)) is { } hex)
            {
                colors.Add(new ColorSelectorThemeColor(key, hex));
            }
        }

        foreach (var (key, resolve) in s_extraThemeColors)
        {
            if (ToHexOrNull(resolve(this)) is { } hex)
            {
                colors.Add(new ColorSelectorThemeColor(key, hex));
            }
        }

        return colors;
    }

    /// <summary>3 UI で共通の意味を持つテーマの色を、WinUI 3 の資源から解決する。</summary>
    /// <param name="key">テーマの色の識別子。</param>
    /// <returns>テーマが決めたブラシ。 解決できない場合は null。</returns>
    private Brush? ResolveCommonThemeBrush(string key) => key switch
    {
        "背景" => ResolveThemeBrush("ApplicationPageBackgroundThemeBrush"),
        "レイヤー" => ResolveThemeBrush("LayerFillColorDefaultBrush"),
        "カード" => ResolveThemeBrush("CardBackgroundFillColorDefaultBrush"),
        "コントロールの背景" => ResolveThemeBrush("ControlFillColorDefaultBrush"),
        "コントロールの枠線" => ResolveThemeBrush("ControlStrokeColorDefaultBrush"),
        "区切り線" => ResolveThemeBrush("DividerStrokeColorDefaultBrush"),
        "文字" => ResolveThemeBrush("TextFillColorPrimaryBrush") ?? _combo.Foreground,
        "副次テキスト" => ResolveThemeBrush("TextFillColorSecondaryBrush"),
        "無効の文字" => ResolveThemeBrush("TextFillColorDisabledBrush"),
        "無効の背景" => ResolveThemeBrush("ControlFillColorDisabledBrush"),
        "アクセント" => ResolveAccentBrush(),
        "アクセント（淡）" => ResolveThemeBrush("SystemAccentColorLight1"),
        "アクセント（濃）" => ResolveThemeBrush("SystemAccentColorDark1"),
        "アクセント文字" => ResolveThemeBrush("AccentTextFillColorPrimaryBrush"),
        "アクセント上の文字" => ResolveThemeBrush("TextOnAccentFillColorPrimaryBrush"),
        "選択の背景" => ResolveThemeBrush("SystemControlHighlightAccentBrush"),
        "ホバーの背景" => ResolveThemeBrush("SubtleFillColorSecondaryBrush"),
        "押下の背景" => ResolveThemeBrush("ControlFillColorSecondaryBrush"),
        "フォーカス" => ResolveThemeBrush("FocusStrokeColorOuterBrush"),
        "エラー" => ResolveThemeBrush("SystemFillColorCriticalBrush"),
        _ => null,
    };

    /// <summary>ブラシを保存値（<c>#AARRGGBB</c>）にする（透過・NULL は項目にしない）。</summary>
    /// <param name="brush">テーマが決めたブラシ。</param>
    /// <returns><c>#AARRGGBB</c> 形式の文字列。 項目にできない場合は <see langword="null"/>。</returns>
    private static string? ToHexOrNull(Brush? brush)
        => brush is SolidColorBrush { Color.A: > 0 } solid
            ? ColorString.ToArgbHex(DrawingColor.FromArgb(solid.Color.A, solid.Color.R, solid.Color.G, solid.Color.B))
            : null;
    /// <summary>テーマの資源をブラシとして取得する（テーマごとに 1 回だけ平坦化する）。</summary>
    /// <param name="key">資源のキー。</param>
    /// <returns>ブラシ。 取得できない場合は null。</returns>
    /// <remarks>
    /// <b>テーマ辞書を先に引く</b>: <see cref="Application.Resources"/> の直下は既定（明色）の値であり、
    /// ルート要素の <c>RequestedTheme</c> をダークにしても直下の値は切り替わらない（実測）。
    /// 実際のテーマに対応する <c>Light</c> / <c>Default</c>（ダーク）の辞書から引き、無い場合だけ直下へ戻す。<br/>
    /// <b>平坦化した表をキャッシュする</b>: 辞書は入れ子（XamlControlsResources）になっており、
    /// キーごとに毎回走査すると一覧を開くたびに大きな費用になる。 テーマかアクセントが変わったときだけ作り直す。
    /// </remarks>
    private Brush? ResolveThemeBrush(string key)
    {
        var accent = CurrentAccentColor();
        if (_themeBrushCache is null || _themeBrushCacheTheme != ActualTheme || _themeBrushCacheAccent != accent)
        {
            _themeBrushCache = BuildThemeBrushCache(ActualTheme == ElementTheme.Light ? "Light" : "Default");
            _themeBrushCacheTheme = ActualTheme;
            _themeBrushCacheAccent = accent;
        }

        return _themeBrushCache.TryGetValue(key, out var brush) ? brush : null;
    }

    /// <summary>現在のアクセント色を取得する（キャッシュの無効判定に使う）。</summary>
    private static Windows.UI.Color CurrentAccentColor()
        => Application.Current?.Resources["SystemAccentColor"] is Windows.UI.Color accent
            ? accent
            : default;

    /// <summary>テーマ辞書と結合した辞書を 1 つの表へ平坦化する。</summary>
    private static Dictionary<string, Brush?> BuildThemeBrushCache(string themeKey)
    {
        var cache = new Dictionary<string, Brush?>(StringComparer.Ordinal);
        if (Application.Current is not { } application)
        {
            return cache;
        }

        AddThemeBrushes(application.Resources, themeKey, cache);

        // テーマ辞書に無い資源は直下から補う
        foreach (var entry in application.Resources)
        {
            if (entry.Key is string key
                && !cache.ContainsKey(key)
                && ToBrush(entry.Value) is { } brush)
            {
                cache[key] = brush;
            }
        }

        return cache;
    }

    /// <summary>辞書と結合した辞書から、指定テーマの資源を平坦化して集める。</summary>
    private static void AddThemeBrushes(
        ResourceDictionary resources,
        string themeKey,
        Dictionary<string, Brush?> cache)
    {
        foreach (var themeEntry in resources.ThemeDictionaries)
        {
            if (themeEntry.Key is string name
                && string.Equals(name, themeKey, StringComparison.Ordinal)
                && themeEntry.Value is ResourceDictionary themeDictionary)
            {
                foreach (var entry in themeDictionary)
                {
                    if (entry.Key is string key
                        && !cache.ContainsKey(key)
                        && ToBrush(entry.Value) is { } brush)
                    {
                        cache[key] = brush;
                    }
                }
            }
        }

        foreach (var merged in resources.MergedDictionaries)
        {
            AddThemeBrushes(merged, themeKey, cache);
        }
    }

    /// <summary>資源の値をブラシへ写す（ブラシでない値は色として扱う）。</summary>
    /// <param name="value">資源の値。</param>
    /// <returns>ブラシ。 ブラシへ写せない場合は null。</returns>
    private static Brush? ToBrush(object? value)
        => value switch
        {
            Brush brush => brush,
            Windows.UI.Color color => new SolidColorBrush(color),
            _ => null,
        };

    /// <summary>テーマのアクセント色を取得する。</summary>
    /// <returns>アクセント色のブラシ。 取得できない場合は null。</returns>
    private static Brush? ResolveAccentBrush()
        => Application.Current?.Resources["SystemAccentColor"] is Windows.UI.Color accent
            ? new SolidColorBrush(accent)
            : null;

    /// <summary>コアの色を WinUI の色へ写す。</summary>
    /// <param name="color">コアの色。</param>
    /// <returns>同じ ARGB を持つ色。</returns>
    private static Windows.UI.Color ToWinUIColor(DrawingColor color)
        => Windows.UI.Color.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>ポップアップの表示位置（アンカーの左端からの相対オフセット）を求める。</summary>
    /// <param name="anchorX">アンカーの左端の位置（ウィンドウ内 DIP）。</param>
    /// <param name="anchorY">アンカーの上端の位置（ウィンドウ内 DIP）。</param>
    /// <param name="anchorHeight">アンカーの高さ（DIP）。</param>
    /// <param name="popupHeight">ポップアップの高さ（DIP）。</param>
    /// <param name="visibleTop">画面の作業領域の上端（ウィンドウ内 DIP。 ウィンドウが画面の上端より上へ出ていれば負になる）。</param>
    /// <param name="visibleBottom">画面の作業領域の下端（ウィンドウ内 DIP）。</param>
    /// <returns>横と縦のオフセット（DIP）。 横はアンカーの左端にそろえ、はみ出しも切り詰めない。</returns>
    /// <remarks>
    /// <b>親ウィンドウの外へはみ出してよい</b>: 縦はアンカーの下へ出す。 下が画面の作業領域に収まらず
    /// 上に収まる場合だけ上へ反転し、どちらにも収まらない場合も切り詰めずに下へ出す。
    /// </remarks>
    internal static (double HorizontalOffset, double VerticalOffset) ResolvePopupOffset(
        double anchorX, double anchorY, double anchorHeight, double popupHeight, double visibleTop, double visibleBottom)
    {
        var below = anchorY + anchorHeight;
        var above = anchorY - popupHeight;
        var verticalOffset = below + popupHeight > visibleBottom && above >= visibleTop
            ? above
            : below;
        return (anchorX, verticalOffset);
    }

    private sealed class PopupHost
    {
        /// <summary>ポップアップへ中身を載せる。</summary>
        /// <param name="content">中身。</param>
        /// <remarks>
        /// <b>表示・非表示の動きを標準の一覧に合わせる</b>: 標準のコンボボックスの一覧と同じ
        /// <see cref="PopupThemeTransition"/> を付け、影（<see cref="ThemeShadow"/>）を落とす。
        /// 影は奥行き（<c>Translation.Z</c>）を与えないと描かれない。
        /// </remarks>
        public PopupHost(UIElement? content)
        {
            Border = new Border
            {
                BorderThickness = new Thickness(PopupBorderThickness),
                CornerRadius = new CornerRadius(PopupCornerRadius),
                Padding = new Thickness(0),
                Shadow = new ThemeShadow(),
                Translation = new System.Numerics.Vector3(0, 0, 32),
                Child = content,
            };
            Popup = new Popup
            {
                Child = Border,
                ChildTransitions = new TransitionCollection
                {
                    new PopupThemeTransition(),
                },
                // 親ウィンドウより大きい一覧を出せるよう、XAML ルートの外へはみ出して表示する
                // （Windows App SDK 1.4 以降は専用のトップレベル HWND で表示される）
                ShouldConstrainToRootBounds = false,
            };
        }

        /// <summary>ライト解除を有効にするかどうか。</summary>
        public bool IsLightDismissEnabled
        {
            get => Popup.IsLightDismissEnabled;
            set => Popup.IsLightDismissEnabled = value;
        }

        /// <summary>ポップアップ本体。</summary>
        public Popup Popup { get; }

        /// <summary>枠線と地色を描くボーダー。</summary>
        public Border Border { get; }

        /// <summary>中身。</summary>
        public UIElement? Content
        {
            get => Border.Child;
            set => Border.Child = value;
        }

        /// <summary>開いているかどうか。</summary>
        public bool IsOpen => Popup.IsOpen;

        /// <summary>閉じる。</summary>
        public void Hide()
            => Popup.IsOpen = false;

        /// <summary>アンカー要素の下へ表示する。</summary>
        public void ShowAt(FrameworkElement anchor)
        {
            if (anchor.XamlRoot is { } root)
            {
                Popup.XamlRoot = root;
                Border.Measure(new Windows.Foundation.Size(
                    double.PositiveInfinity,
                    double.PositiveInfinity));

                var transform = anchor.TransformToVisual(root.Content);
                var point = transform.TransformPoint(new Windows.Foundation.Point(0, 0));
                var height = Border.DesiredSize.Height;

                // 反転の判定は画面の作業領域で行う（親ウィンドウの高さで判定すると、画面の下端に寄せた
                // ウィンドウで一覧が画面の外へ出る。 上に収まらないときは切り詰めずに下へ出す）
                var visibleTop = 0.0;
                var visibleBottom = root.Size.Height;
                if (TryResolveWorkAreaInRoot(root, out var workTop, out var workBottom))
                {
                    visibleTop = workTop;
                    visibleBottom = workBottom;
                }

                var (horizontalOffset, verticalOffset) = ResolvePopupOffset(
                    point.X, point.Y, anchor.ActualHeight, height, visibleTop, visibleBottom);

                Popup.HorizontalOffset = horizontalOffset;
                Popup.VerticalOffset = verticalOffset;
            }

            Popup.IsOpen = true;
        }

        /// <summary>モニターの作業領域を XAML ルート内の DIP の縦範囲へ写す。</summary>
        /// <param name="root">XAML のルート。</param>
        /// <param name="top">作業領域の上端（ルート内 DIP）。</param>
        /// <param name="bottom">作業領域の下端（ルート内 DIP）。</param>
        /// <returns>写せた場合は true。 ウィンドウを特定できない場合は false（呼び出し側は親ウィンドウの範囲を使う）。</returns>
        private static bool TryResolveWorkAreaInRoot(XamlRoot root, out double top, out double bottom)
        {
            top = 0;
            bottom = 0;
            var handle = Microsoft.UI.Win32Interop.GetWindowFromWindowId(root.ContentIslandEnvironment.AppWindowId);
            if (handle == IntPtr.Zero || WinMonitorWorkArea.GetWorkArea(handle) is not { } area)
            {
                return false;
            }

            if (!new WinWindowService().TryClientToScreen(EsWindow.FromHandle(handle), new EsPointInt(0, 0), out var client))
            {
                return false;
            }

            var scale = root.RasterizationScale > 0 ? root.RasterizationScale : 1.0;
            top = (area.Y - client.Y) / scale;
            bottom = (area.Y + area.Height - client.Y) / scale;
            return true;
        }
    }
}
