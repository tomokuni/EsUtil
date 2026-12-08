using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.UI.Xaml;
using Windows.Foundation;

using EsUtil.Feature.ColumnPacking;
using static EsUtil.Feature.ColumnPacking.ColumnPacker;

namespace EsUtil.Ui.WinUI3.ColumnPacking;

/// <summary><b>垂直方向にアイテムを複数列配置し、高さを自動計算するカスタムパネル</b></summary>
/// <remarks>
/// Panel から継承し、ItemsSource と XAML で直接追加された子要素の両方を同時に扱う機能を提供するベースクラスです。<br/>
/// ItemsControl の ItemsPanel として 100% 置き換え可能な互換性を提供します。<br/>
/// <br/>
/// 【特徴】<br/>
/// • DualSourceItemsPanel から継承（ItemsControl の ItemsPanel として使用可能）<br/>
/// • ColumnPacker.Solve() の結果を直接反映<br/>
/// • 行間・列間スペースを制御可能な DependencyProperty<br/>
/// • 3 種類のアルゴリズム（DynamicProgramming/BinarySearch/Greedy）をサポート<br/>
/// • ベースクラスから継承したデバッグプロパティで実行状態をモニタリング可能<br/>
/// <br/>
/// 【ベースクラスのデバッグプロパティ】<br/>
/// • LastChildCount：最後のレイアウト計算時の子要素数<br/>
/// • IsManagerInitialized：ItemsManager が初期化済みかどうか<br/>
/// • IsItemsSourceConnected：ItemsSource と ItemTemplate が両方設定済みかどうか<br/>
/// • DirectChildItemsCount：直接保存された子要素の数<br/>
/// <br/>
/// 【計算フロー】<br/>
/// 1. MeasureOverride：各子要素を測定し、最適レイアウトを計算<br/>
/// 2. ArrangeOverride：計算結果に基づいて各子要素を配置<br/>
/// <br/>
/// </remarks>
public partial class ColumnPackingPanel : DualSourceItemsPanel
{
    /// <summary><b>子要素の作業領域</b>（計測・配置のたびに詰め直す）。</summary>
    private readonly List<FrameworkElement> _childElements = [];

    /// <summary><b>最後に計算したレイアウト結果</b></summary>
    /// <remarks>
    /// デバッグやモニタリング用に保持<br/>
    /// </remarks>
    protected ColumnPacker? Layout { get; set; }

    /// <summary><b>詰め込み器を作ったときの項目の大きさ</b>（項目が変わったかの判定に使う）。</summary>
    private (double Width, double Height)[] _layoutItems = [];

    /// <summary>詰め込み器が持つ項目と一致するかを返す。</summary>
    /// <param name="items">今回測った項目の大きさ。</param>
    /// <returns>一致する場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// <b>詰め込み器は項目を差し替えられない</b>: 作成時の項目を保持するため、項目が変わったら
    /// 作り直す（作り直さないと、増えた項目が配置されない。実測: 22 件から 200 件へ増やしても 22 件のまま）。
    /// </remarks>
    private bool LayoutItemsMatch((double Width, double Height)[] items)
    {
        if (_layoutItems.Length != items.Length)
        {
            return false;
        }

        for (var i = 0; i < items.Length; i++)
        {
            if (_layoutItems[i] != items[i])
            {
                return false;
            }
        }

        return true;
    }


    /// <summary><b>行間スペースを指定する DependencyProperty</b></summary>
    /// <remarks>
    /// デフォルト: 8.0 DIP<br/>
    /// </remarks>
    public static readonly DependencyProperty RowSpaceProperty = DependencyProperty.Register(
        nameof(RowSpace),
        typeof(double),
        typeof(ColumnPackingPanel),
        new PropertyMetadata(8.0, OnLayoutPropertyChanged));

    /// <summary><b>列間スペースを指定する DependencyProperty</b></summary>
    /// <remarks>
    /// デフォルト: 8.0 DIP<br/>
    /// </remarks>
    public static readonly DependencyProperty ColumnSpaceProperty = DependencyProperty.Register(
        nameof(ColumnSpace),
        typeof(double),
        typeof(ColumnPackingPanel),
        new PropertyMetadata(8.0, OnLayoutPropertyChanged));

    /// <summary><b>最大列数を指定する DependencyProperty</b></summary>
    /// <remarks>
    /// デフォルト: 10<br/>
    /// </remarks>
    public static readonly DependencyProperty ColumnLimitProperty = DependencyProperty.Register(
        nameof(ColumnLimit),
        typeof(int),
        typeof(ColumnPackingPanel),
        new PropertyMetadata(10, OnLayoutPropertyChanged));

    /// <summary><b>使用するアルゴリズムを指定する DependencyProperty</b></summary>
    /// <remarks>
    /// デフォルト: BinarySearch<br/>
    /// </remarks>
    public static readonly DependencyProperty MethodProperty = DependencyProperty.Register(
        nameof(Method),
        typeof(Method),
        typeof(ColumnPackingPanel),
        new PropertyMetadata(Method.BinarySearch, OnLayoutPropertyChanged));

    /// <summary><b>行間スペース（DIP）</b></summary>
    /// <remarks>
    /// デフォルト: 8.0 DIP<br/>
    /// </remarks>
    public double RowSpace
    {
        get => (double)GetValue(RowSpaceProperty);
        set => SetValue(RowSpaceProperty, value);
    }

    /// <summary><b>列間スペース（DIP）</b></summary>
    /// <remarks>
    /// デフォルト: 8.0 DIP<br/>
    /// </remarks>
    public double ColumnSpace
    {
        get => (double)GetValue(ColumnSpaceProperty);
        set => SetValue(ColumnSpaceProperty, value);
    }

    /// <summary><b>最大列数</b></summary>
    /// <remarks>
    /// デフォルト: 10<br/>
    /// </remarks>
    public int ColumnLimit
    {
        get => (int)GetValue(ColumnLimitProperty);
        set => SetValue(ColumnLimitProperty, value);
    }

    /// <summary><b>使用するアルゴリズム</b></summary>
    /// <remarks>
    /// デフォルト: BinarySearch<br/>
    /// </remarks>
    public Method Method
    {
        get => (Method)GetValue(MethodProperty);
        set => SetValue(MethodProperty, value);
    }

    /// <summary><b>DependencyProperty 変更時のコールバック</b></summary>
    /// <remarks>
    /// レイアウト再計算が必要な場合に InvalidateMeasure() を呼び出す<br/>
    /// プロパティの変更は Information で記録する（利用者が設定を変える操作であり、結果の解釈に要る）。<br/>
    /// </remarks>
    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var panel = (ColumnPackingPanel)d;
        panel.LogSettingChanged(e);
        // レイアウトキャッシュを無効化
        panel.Layout = null;
        // DependencyProperty も null にリセット
        panel.UpdateLayoutResultProperties();
        panel.InvalidateMeasure();
    }

    /// <summary>プロパティの変更をログへ記録する。</summary>
    /// <param name="e">変更の内容。</param>
    /// <remarks>
    /// WinUI の <see cref="DependencyProperty"/> は名前を持たないため、登録した静的フィールドとの比較で名前を求める<br/>
    /// （名前を求める処理を 1 か所に閉じ、呼び出し側は変更の内容を渡すだけにする）。<br/>
    /// 数値は自然な小数表記（<c>0.#</c>）で整形する（同値の再設定では出力しない）。
    /// </remarks>
    private void LogSettingChanged(DependencyPropertyChangedEventArgs e)
    {
        var name = e.Property == ColumnLimitProperty ? nameof(ColumnLimit)
            : e.Property == RowSpaceProperty ? nameof(RowSpace)
            : e.Property == ColumnSpaceProperty ? nameof(ColumnSpace)
            : e.Property == MethodProperty ? nameof(Method)
            : "unknown";
        _log.LogSettingChanged(name, e.OldValue, e.NewValue);
    }

    /// <summary>プロパティの変更を記録するロガー（未設定は <see cref="NullLogger"/>）。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>ログの接頭辞（未設定は null。 既定値は定義クラスが持つ）。</summary>
    private string? _logPrefix;

    /// <summary>生成の記録を出力済みかどうか（ロガーの初回設定時に 1 度だけ出力する）。</summary>
    private bool _createdLogged;

    /// <summary>直近に記録したレイアウト結果の署名（同じ結果を繰り返し記録しないための比較キー）。</summary>
    private string? _lastLayoutSignature;

    /// <summary>直前に確定した幅の上限（DIP。 0 は未確定）。</summary>
    /// <remarks>
    /// <b>幅が確定しないパスがあるため保持する</b>: <c>ScrollViewer</c> は内容を「無限大の幅」と<br/>
    /// 「表示領域の幅」の両方で測ることがあり、無限大のパスで別の結果を返すと 2 つのレイアウトが交互に現れて確定しない。<br/>
    /// 無限大・0 以下のときは直前の幅を使う（どの UI でも同じ結果になるようにする）。
    /// </remarks>
    private double _lastWidthLimit;

    /// <summary>ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定すると <see cref="NullLogger"/> になる（出力なし）。</value>
    /// <remarks>
    /// <b>頻度でレベルを分ける</b>: プロパティの変更は <c>Information</c>、レイアウト結果の変化は <c>Debug</c>、<br/>
    /// 項目ごとの座標は <c>Trace</c> で出力する（<c>.github/ログ規約.md</c> §2）。<br/>
    /// 初回の設定時に生成（初期設定の値）を 1 度だけ記録する。
    /// </remarks>
    public ILogger Logger
    {
        get => _log;
        set
        {
            _log = value ?? NullLogger.Instance;
            LogFacadeCreatedOnce();
        }
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞（例: <c>[ColumnPacking]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    /// <remarks>接頭辞は本層のログ定義（<see cref="ColumnPackingLogMessage"/>）が保持する（アセンブリで 1 つ）。</remarks>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
            ColumnPackingLogMessage.Prefix = string.IsNullOrWhiteSpace(value) ? ColumnPackingLogMessage.DefaultPrefix : value;
        }
    }

    /// <summary>ロガーが設定された時点で生成を 1 度だけ記録する。</summary>
    private void LogFacadeCreatedOnce()
    {
        if (_createdLogged)
        {
            return;
        }

        _createdLogged = true;
        _log.LogFacadeCreated(ColumnLimit, RowSpace, ColumnSpace, Method.ToString());
    }

    /// <summary>レイアウト結果が変化していれば記録する（同じ結果の繰り返しは記録しない）。</summary>
    /// <param name="itemY">項目ごとの Y 座標（<c>Trace</c> で使う。 整形は定義側で行う）。</param>
    private void LogLayoutResultIfChanged(IReadOnlyList<double> itemY)
    {
        if (Layout is null)
        {
            return;
        }

        var result = Layout.GetLastResult();
        var segments = Layout.GetLastColumnSegments();
        var segmentsText = "[" + string.Join(",", segments.Select(static seg => seg.EndIndex)) + "]";

        // 丸めた値で比較する（レイアウトの再計算で同じ結果が繰り返し届くため、変化したときだけ記録する）
        var signature = string.Join(
            "/",
            ColumnPackingLogMessage.Format(result.UsedWidth),
            ColumnPackingLogMessage.Format(result.MinHeight),
            segmentsText);
        if (string.Equals(signature, _lastLayoutSignature, StringComparison.Ordinal))
        {
            return;
        }

        _lastLayoutSignature = signature;
        _log.LogLayoutChanged(result.UsedWidth, result.MinHeight, segments.Length, segmentsText);
        _log.LogLayoutItems(itemY);
    }


    /// <summary><b>使用された幅を指定する DependencyProperty</b></summary>
    /// <remarks>
    /// Layout.Solve() の結果から自動更新されます。未計算時は null。<br/>
    /// </remarks>
    public static readonly DependencyProperty LayoutUsedWidthProperty = DependencyProperty.Register(
        nameof(LayoutUsedWidth),
        typeof(double?),
        typeof(ColumnPackingPanel),
        new PropertyMetadata(null));

    /// <summary><b>最小高さを指定する DependencyProperty</b></summary>
    /// <remarks>
    /// Layout.Solve() の結果から自動更新されます。未計算時は null。<br/>
    /// </remarks>
    public static readonly DependencyProperty LayoutMinHeightProperty = DependencyProperty.Register(
        nameof(LayoutMinHeight),
        typeof(double?),
        typeof(ColumnPackingPanel),
        new PropertyMetadata(null));

    /// <summary><b>計算されたレイアウトの列数を指定する DependencyProperty</b></summary>
    /// <remarks>
    /// Layout.GetLastColumnSegments() の長さから自動更新されます。未計算時は null。<br/>
    /// </remarks>
    public static readonly DependencyProperty LayoutColumnCountProperty = DependencyProperty.Register(
        nameof(LayoutColumnCount),
        typeof(int?),
        typeof(ColumnPackingPanel),
        new PropertyMetadata(null));

    /// <summary><b>計算されたレイアウトの列セグメント情報を指定する DependencyProperty</b></summary>
    /// <remarks>
    /// Layout.GetLastColumnSegments() の結果から自動更新されます。未計算時は null。<br/>
    /// </remarks>
    public static readonly DependencyProperty LayoutColumnSegmentsProperty = DependencyProperty.Register(
        nameof(LayoutColumnSegments),
        typeof(string),
        typeof(ColumnPackingPanel),
        new PropertyMetadata(null));

    /// <summary><b>使用された幅（DIP）</b></summary>
    /// <remarks>
    /// Layout.Solve() の結果から自動更新されます。未計算時は null。<br/>
    /// </remarks>
    public double? LayoutUsedWidth
    {
        get => (double?)GetValue(LayoutUsedWidthProperty);
        private set => SetValue(LayoutUsedWidthProperty, value);
    }

    /// <summary><b>最小高さ（DIP）</b></summary>
    /// <remarks>
    /// Layout.Solve() の結果から自動更新されます。未計算時は null。<br/>
    /// </remarks>
    public double? LayoutMinHeight
    {
        get => (double?)GetValue(LayoutMinHeightProperty);
        private set => SetValue(LayoutMinHeightProperty, value);
    }

    /// <summary><b>計算されたレイアウトの列数</b></summary>
    /// <remarks>
    /// Layout.GetLastColumnSegments() の長さから自動更新されます。未計算時は null。<br/>
    /// </remarks>
    public int? LayoutColumnCount
    {
        get => (int?)GetValue(LayoutColumnCountProperty);
        private set => SetValue(LayoutColumnCountProperty, value);
    }

    /// <summary><b>計算されたレイアウトの列セグメント情報</b></summary>
    /// <remarks>
    /// Layout.GetLastColumnSegments() の結果から自動更新されます。未計算時は null。<br/>
    /// </remarks>
    public string? LayoutColumnSegments
    {
        get => (string?)GetValue(LayoutColumnSegmentsProperty);
        private set => SetValue(LayoutColumnSegmentsProperty, value);
    }

    /// <summary><b>Layout の結果を DependencyProperty に反映します</b></summary>
    /// <remarks>
    /// MeasureOverride から呼び出されます。<br/>
    /// </remarks>
    /// <summary>レイアウト結果（使用幅・最小高さ・列数・列の区切り）が変わったときに発生する。</summary>
    /// <remarks>ホストが結果を画面へ出すための通知である。 サイズが変わらない再レイアウト（設定の変更）でも発生する。</remarks>
    public event EventHandler? LayoutResultChanged;

    /// <summary><see cref="LayoutResultChanged"/> を発生させる。</summary>
    private void RaiseLayoutResultChanged() => LayoutResultChanged?.Invoke(this, EventArgs.Empty);

    private void UpdateLayoutResultProperties()
    {
        if (Layout is null)
        {
            LayoutUsedWidth = null;
            LayoutMinHeight = null;
            LayoutColumnCount = null;
            LayoutColumnSegments = null;
        }
        else
        {
            var result = Layout.GetLastResult();
            LayoutUsedWidth = result.UsedWidth;
            LayoutMinHeight = result.MinHeight;

            var segments = Layout.GetLastColumnSegments();
            LayoutColumnCount = segments.Length;
            LayoutColumnSegments = "[" + string.Join(",", segments.Select(seg => seg.EndIndex)) + "]";
            RaiseLayoutResultChanged();
        }
    }


    /// <summary><b>DependencyProperty が変更されたときに呼び出されます</b></summary>
    /// <remarks>
    /// ベースクラスのイベントを受け取り、カスタム処理を実行できます。<br/>
    /// </remarks>
    protected override void OnDependencyPropertyChangedInternal(DependencyPropertyChangedEventArgs e)
    {
        base.OnDependencyPropertyChangedInternal(e);

        // 派生クラスで全プロパティ変更を監視する場合
        // if (e.Property == ItemsSourceProperty) { ... }
        // if (e.Property == ItemTemplateProperty) { ... }
        // if (e.Property == ItemsSourceFirstProperty) { ... }
    }

    /// <summary><b>ItemsSource が変更されたときに呼び出されます</b></summary>
    /// <remarks>
    /// ベースクラスの RebuildItems() 後に実行されます。<br/>
    /// </remarks>
    protected override void OnItemsSourceChangedInternal()
    {
        base.OnItemsSourceChangedInternal();

        // Layout キャッシュを無効化
        Layout = null;
        // DependencyProperty もリセット
        UpdateLayoutResultProperties();
    }

    /// <summary><b>ItemTemplate が変更されたときに呼び出されます</b></summary>
    /// <remarks>
    /// ベースクラスの RebuildItems() 後に実行されます。<br/>
    /// </remarks>
    protected override void OnItemTemplateChangedInternal()
    {
        base.OnItemTemplateChangedInternal();

        // Layout キャッシュを無効化
        Layout = null;
        // DependencyProperty もリセット
        UpdateLayoutResultProperties();
    }

    /// <summary><b>ItemsSourceFirst が変更されたときに呼び出されます</b></summary>
    /// <remarks>
    /// ベースクラスの RebuildItems() 後に実行されます。<br/>
    /// </remarks>
    protected override void OnItemsSourceFirstChangedInternal()
    {
        base.OnItemsSourceFirstChangedInternal();

        // Layout キャッシュを無効化
        Layout = null;
        // DependencyProperty もリセット
        UpdateLayoutResultProperties();
    }


    /// <summary><b>測定をオーバーライドします</b></summary>
    /// <remarks>
    /// 【処理フロー】<br/>
    /// 1. 子要素がない場合：(0, 0) を返す<br/>
    /// 2. 各子要素を無限サイズで測定（自然サイズ取得）<br/>
    /// 3. ColumnPacking.Solve() で最適レイアウトを計算<br/>
    /// 4. 計算結果から必要なサイズ（MinHeight, UsedWidth）を返す<br/>
    /// </remarks>
    /// <param name="availableSize">利用可能なサイズ</param>
    /// <returns>パネルが必要とするサイズ</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        // 子要素がない場合
        if (Children.Count == 0)
            return new Size(0, 0);

        // 子要素を抽出
        var childElements = ChildElements();
        if (childElements.Count == 0)
            return new Size(0, 0);

        // アイテムサイズを構築
        var inf = new Size(double.PositiveInfinity, double.PositiveInfinity);
        foreach (var el in childElements) el.Measure(inf);
        var items = new (double Width, double Height)[childElements.Count];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = (childElements[i].DesiredSize.Width, childElements[i].DesiredSize.Height);
        }

        // ColumnPacking インスタンスを作成（項目が変わったら作り直す）
        if (Layout is null || !LayoutItemsMatch(items))
        {
            Layout = new ColumnPacker(items, (RowSpace, ColumnSpace), ColumnLimit);
            _layoutItems = items;
        }

        Layout.CurrentMethod = Method;

        // 幅の上限を決める。 無限大・0 以下（幅が未確定のパス）は直前に確定した幅を使う
        double widthLimit = ResolveWidthLimit(availableSize.Width);

        // 幅がまだ分からない場合は列数の制約が無いため 1 列として扱う（幅の制約が無いホスト向け）
        if (!(widthLimit > 0.0))
        {
            var single = Layout.SolveSingleColumnLayout();
            UpdateLayoutResultProperties();
            LogLayoutResultIfChanged((double[])[.. Layout.GetLastItemLayouts().Select(static layout => layout.Y)]);
            return new Size(single.UsedWidth, single.MinHeight);
        }

        _lastWidthLimit = widthLimit;

        // ColumnPacking で最適レイアウトを計算
        var (UsedWidth, MinHeight) = Layout.Solve(widthLimit);

        // Layout 計算結果を DependencyProperty に反映
        UpdateLayoutResultProperties();

        // レイアウト結果が変化したときだけ記録する（Debug。 項目ごとの座標は Trace）
        LogLayoutResultIfChanged((double[])[.. Layout.GetLastItemLayouts().Select(static layout => layout.Y)]);

        // 必要なサイズを返す
        return new Size(UsedWidth, MinHeight);
    }

    /// <summary><b>配置をオーバーライドします</b></summary>
    /// <remarks>
    /// 【処理フロー】<br/>
    /// 1. 子要素がない場合：終了<br/>
    /// 2. MeasureOverride で計算済みのキャッシュを活用<br/>
    /// 3. GetItemLayouts() で各子要素の座標を取得<br/>
    /// 4. Arrange() で各要素を配置<br/>
    /// </remarks>
    /// <param name="finalSize">最終的に割り当てられたサイズ</param>
    /// <returns>実際に使用したサイズ</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        // 子要素がない場合またはレイアウト結果が無効な場合
        if (Children.Count == 0 || Layout is null)
            return finalSize;

        // 計算結果から各子要素の座標とサイズを取得
        var childElements = ChildElements();
        var itemLayouts = Layout.GetLastItemLayouts();

        // Arrange() で各要素を配置
        int layoutIndex = 0;
        foreach (var layout in itemLayouts)
        {
            if (layoutIndex >= childElements.Count)
                break;

            childElements[layoutIndex].Arrange(new Rect(layout.X, layout.Y, layout.Width, layout.Height));
            layoutIndex++;
        }

        return finalSize;
    }

    /// <summary>幅の上限を決める（確定しないパスでは直前に確定した幅を使う）。</summary>
    /// <param name="availableWidth">親から提示された幅。</param>
    /// <returns>幅の上限。 まだ分からない場合は 0。</returns>
    private double ResolveWidthLimit(double availableWidth)
        => !double.IsInfinity(availableWidth) && availableWidth > 0.0 ? availableWidth : _lastWidthLimit;

    /// <summary><b>子要素を抽出します（LINQ Iterator なし）</b></summary>
    /// <returns>フィルタリングされた FrameworkElement のリスト（計測・配置で使い回す作業領域）</returns>
    /// <remarks>
    /// 計測のたびに配列を作らないよう、リストを 1 つだけ保持して詰め直す。<br/>
    /// 返すリストは次の呼び出しで書き換わるため、呼び出し元はその場で使い切ること。
    /// </remarks>
    private List<FrameworkElement> ChildElements()
    {
        _childElements.Clear();
        foreach (var child in Children)
        {
            if (child is FrameworkElement element)
            {
                _childElements.Add(element);
            }
        }

        return _childElements;
    }

}
