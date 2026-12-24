using EsUtil.Platform.Core.Common;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Logging;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinUI3.Interop;
using EsUtil.Ui.WinUI3.Interop.Imaging;
using EsUtil.Ui.WinUI3.Thumbnail.Logging;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using EsUtil.Feature.Thumbnail.Core.Internal;

namespace EsUtil.Ui.WinUI3.Thumbnail;

/// <summary>サムネイル一覧の WinUI 3 版コントロール（折り返し・下端揃え・スクロール・ホバー・選択）。</summary>
/// <remarks>
/// <b>2 つのページで同じ見た目にする</b>: 枠・影・名前の行・ホバー・並べ方をここ 1 か所に置き、<br/>
/// ページは並べる画像と名前を渡すだけにする。<br/>
/// <br/>
/// <b>並べ方</b>: 列数・行の高さ・下端揃えはコア（<see cref="ThumbnailLayout"/>）が単一所有する。<br/>
/// <b>見た目</b>: 色・影・名前の体裁は提示層（<see cref="ThumbnailPresenter"/>）が単一所有する。<br/>
/// <b>本クラスが持つもの</b>: スクロール・入力の受付・要素の配置だけである。<br/>
/// <br/>
/// <b>WinUI 3 の標準パネルには任意の大きさの子を折り返すパネルが無い</b>ため、列数を計算して<br/>
/// <see cref="Canvas"/> へ絶対配置する（コアの計算が返す矩形をそのまま使う）。
/// </remarks>
public sealed partial class ThumbnailControl : Grid
{
    /// <summary>項目を置く面（配置はコアの計算に従う）。</summary>
    private readonly ThumbnailCanvas _canvas;

    /// <summary>スクロール。</summary>
    private readonly ScrollViewer _scroll;

    /// <summary>並べる項目。</summary>
    private readonly List<ThumbnailItem> _items = [];

    /// <summary>サムネイル項目の保持データ。</summary>
    private sealed class ThumbnailItem(EsReadOnlyBitmap? image, string caption, string? toolTip, object? tag)
    {
        public EsReadOnlyBitmap? Image { get; set; } = image;
        public string Caption { get; set; } = caption;
        public string? ToolTip { get; set; } = toolTip;
        public object? Tag { get; set; } = tag;
        public double ImageHeight { get; set; }
    }

    /// <summary>選択（単一選択の規則はコアが単一所有する）。</summary>
    private readonly ThumbnailSelection _selection = new();

    /// <summary>ホバー中の添字。</summary>
    private int _hoveredIndex = -1;

    /// <summary>ログの出力先（未設定は <see cref="NullLogger"/>）。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>描画計画の解決で使う文字の実寸の測定（計測の失敗をログへ記録する）。</summary>
    private ThumbnailTextMeasure? _measureText;

    /// <summary>ログの接頭辞（未設定は null。 既定値は定義クラスが持つ）。</summary>
    private string? _logPrefix;

    /// <summary>サムネイル一覧のコントロールを生成する。</summary>
    public ThumbnailControl()
    {
        Presentation = new ThumbnailPresenter();
        _canvas = new ThumbnailCanvas(this)
        {
            // 背景が未設定の要素はヒット テストの対象にならず、ポインターの位置も取得できない
            Background = new SolidColorBrush(Colors.Transparent),
        };
        _scroll = new ScrollViewer
        {
            Padding = new Thickness(0),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = new SolidColorBrush(Colors.Transparent),
            Content = _canvas,
        };

        Children.Add(_scroll);

        // ホバーは一覧の領域で位置から判定する（子要素のヒット テストに依存しない）
        _scroll.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler(OnPointerMoved), handledEventsToo: true);
        _scroll.PointerExited += (_, _) => SetHovered(-1);
        _scroll.PointerPressed += OnPointerPressed;
        _scroll.DoubleTapped += OnDoubleTapped;
        _scroll.ViewChanged += (_, _) =>
        {
            _canvas.RefreshVirtualItems();
            ScrollChanged?.Invoke(this, EventArgs.Empty);
        };

        _selection.Changed += (_, e) =>
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);

            // 変更前と変更後の両方を描き直す（前の項目に選択の見た目が残らないようにする）
            RefreshStates(e.PreviousIndex, e.Index);
        };

        // テーマはフレームワークが切り替える（明暗で色が変わるため、切り替わったら解決し直す）
        ActualThemeChanged += (_, _) => OnThemeChanged();
    }

    /// <summary>一覧がスクロールされたときに発生する。</summary>
    public event EventHandler? ScrollChanged;

    /// <summary>選択中の添字が変わったときに発生する。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>項目が 2 回押されたときに発生する。</summary>
    public event EventHandler<ThumbnailActivatedEventArgs>? ItemActivated;

    /// <summary>提示層（設定・外観・描画計画）を取得する。</summary>
    internal ThumbnailPresenter Presentation { get; }

    /// <summary>ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定すると <see cref="NullLogger"/> になる。</value>
    /// <remarks>
    /// 設定・外観の変更は提示層が記録し、選択の変更はコア（<see cref="ThumbnailSelection"/>）が記録する。<br/>
    /// 本コントロールは画像と項目数の変更を記録するため、同じロガーを両者へ渡す。
    /// </remarks>
    public ILogger Logger
    {
        get => _log;
        set
        {
            _log = value ?? NullLogger.Instance;
            Presentation.Logger = _log;
            _selection.Logger = _log;
        }
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞（例: <c>[Thumbnail]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    /// <remarks>
    /// 本コントロールのログ定義（<see cref="ThumbnailLogMessage"/>）の接頭辞を設定し、<br/>
    /// 機能アセンブリのログ定義（コアと提示層で共有）へ適用する（全層のログが同じ接頭辞になる）。
    /// </remarks>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
            Presentation.LogPrefix = value;
            _selection.LogPrefix = value;
        }
    }

    /// <summary>計算に必要な設定を取得または設定する。</summary>
    /// <value>設定。 既定は <see cref="ThumbnailOptions.Default"/>。</value>
    public ThumbnailOptions Options
    {
        get => Presentation.Options;
        set
        {
            Presentation.Options = value;
            RefreshLayout();
        }
    }

    /// <summary>外観を取得または設定する。</summary>
    /// <value>外観。 既定は <see cref="ThumbnailAppearance.Default"/>。</value>
    public ThumbnailAppearance Appearance
    {
        get => Presentation.Appearance;
        set
        {
            Presentation.Appearance = value;
            RefreshLayout();
        }
    }


    /// <summary>描画計画を差し替える関数を取得または設定する。</summary>
    /// <value>提示層が解決した計画を受け取り、置き換えた計画を返す関数。 null の場合は既定の計画を使う。</value>
    /// <remarks>
    /// 矩形の並びで表せる装飾とラベルの文言・位置は本関数で差し替える（色・表示可否は <see cref="Appearance"/>）。<br/>
    /// 受け取る計画は提示層が解決済みであるため、本関数は値の置き換えだけで完結する<br/>
    /// （<c>plan with { ... }</c>）。 <b>純粋関数（同じ入力に同じ出力）にすること</b>。<br/>
    /// 他の UI 版（Loupe / Marquee）と同じ入口であり、派生せずに見た目を変えられる。<br/>
    /// <b>設定すると即座に反映する</b>（計画を解決し直して描き直す）。 null へ戻すと既定の計画へ戻る。
    /// </remarks>
    public Func<ThumbnailDrawPlan, ThumbnailDrawPlan>? DrawPlanResolver
    {
        get => _drawPlanResolver;
        set
        {
            _drawPlanResolver = value;
            RefreshLayout();
        }
    }

    /// <summary>描画計画を差し替える関数の保持先。<see cref="DrawPlanResolver"/> が変更時に反映する。</summary>
    private Func<ThumbnailDrawPlan, ThumbnailDrawPlan>? _drawPlanResolver;
    /// <summary>現在のテーマが暗色かどうかを取得する。</summary>
    /// <value>ダークの場合は true。</value>
    /// <remarks>
    /// <b>テーマはフレームワークが決める</b>: <see cref="FrameworkElement.ActualTheme"/> をそのまま読む<br/>
    /// （ホストが明暗を指定する必要はない）。 テーマが切り替わると <c>ActualThemeChanged</c> が届き、<br/>
    /// 本コントロールが自動で見た目を解決し直す（<see cref="RefreshLayout"/>）。
    /// </remarks>
    private bool IsDarkTheme => ActualTheme == ElementTheme.Dark;

    /// <summary>テーマが決めた文字色を <c>0xAARRGGBB</c> で取得する。</summary>
    /// <param name="tile">対象の項目（名前の要素が実効の文字色を持つ）。</param>
    /// <returns>文字色（解決できない場合は 0）。</returns>
    private static uint ResolveTextColorArgb(ThumbnailTile tile)
        => tile.LabelForeground is SolidColorBrush brush ? ToArgb(brush.Color) : 0u;

    /// <summary>テーマが決めたアクセント色を <c>0xAARRGGBB</c> で取得する。</summary>
    /// <returns>アクセント色（解決できない場合は 0）。</returns>
    private static uint ResolveAccentColorArgb()
        => Application.Current?.Resources["SystemAccentColor"] is Windows.UI.Color accent ? ToArgb(accent) : 0u;

    /// <summary>色を <c>0xAARRGGBB</c> にする。</summary>
    /// <param name="color">色。</param>
    /// <returns>色（<c>0xAARRGGBB</c>）。</returns>
    private static uint ToArgb(Windows.UI.Color color)
        => color.ToPackedArgb();

    /// <summary>画像の幅（DIP）を取得または設定する。</summary>
    /// <value>表示モードの一辺。 0 以下の指定は既定の下限へ引き上げる。</value>
    /// <remarks>変更すると配置を解決し直す（画像の高さと行の高さが変わる）。</remarks>
    public double ImageWidth
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            var previous = field;
            field = value;
            _log.LogSettingChangedTrace(nameof(ImageWidth), NumberText.Format(previous), NumberText.Format(value), prefix: _logPrefix);
            InvalidateMeasure();
            RefreshLayout();
        }
    } = 96;

    /// <summary>項目数を取得する。</summary>
    public int ItemCount => _items.Count;

    /// <summary>現在保持する可視要素数（テスト用）。</summary>
    internal int VirtualItemCount => _canvas.VisibleTileCount;

    /// <summary>再利用待ちの要素数（テスト用）。</summary>
    internal int VirtualTilePoolCount => _canvas.VirtualTilePoolCount;

    /// <summary>プールから再利用した要素数（テスト用）。</summary>
    internal int VirtualTileReuseCount => _canvas.VirtualTileReuseCount;

    /// <summary>選択中の添字を取得または設定する。</summary>
    /// <value>項目の添字。 選択が無い場合は -1。</value>
    public int SelectedIndex
    {
        get => _selection.Index;
        set => _selection.TrySelect(value, _items.Count);
    }

    /// <summary>見えている項目の範囲を取得する。</summary>
    /// <value>ビューポートと交差する項目の範囲。 項目が無い場合は空。</value>
    public ThumbnailRange VisibleRange
        => _canvas.Layout?.GetVisibleRange(_scroll.VerticalOffset, _scroll.ViewportHeight) ?? ThumbnailRange.Empty;

    /// <summary>項目の外枠の矩形（内容の座標）を取得する。</summary>
    /// <param name="index">項目の添字。</param>
    /// <returns>外枠の矩形。 未レイアウト・範囲外の場合は空の矩形。</returns>
    public EsRect GetSlotBounds(int index) => _canvas.Layout?.GetSlot(index) ?? EsRect.Empty;

    /// <summary>一覧を空にする。</summary>
    public void ClearItems()
    {
        var previous = _items.Count;
        _hoveredIndex = -1;
        _selection.TryClear();
        _items.Clear();
        _canvas.Clear();
        _canvas.Invalidate();
        _log.LogItemCountChanged(previous, 0, prefix: _logPrefix);
    }

    /// <summary>サムネイルを 1 件追加する。</summary>
    /// <param name="image">表示する画像。 null の場合は画像を描かない（代替画像を渡す）。</param>
    /// <param name="caption">サムネイルの下へ表示する名前。</param>
    /// <param name="toolTip">ツールヒント。 null または空の場合は表示しない。</param>
    /// <param name="tag">2 回押しの通知へ渡す任意の値。</param>
    /// <returns>追加した項目の添字。</returns>
    public int Add(
        EsReadOnlyBitmap? image, string caption, string? toolTip = null, object? tag = null)
    {
        var previous = _items.Count;
        _items.Add(new ThumbnailItem(image, caption, toolTip, tag));
        _canvas.Invalidate();
        _log.LogItemCountChanged(previous, _items.Count, prefix: _logPrefix);
        return _items.Count - 1;
    }

    /// <summary>項目の画像を差し替える。</summary>
    /// <param name="index">項目の添字。</param>
    /// <param name="image">新しい画像。 null の場合は画像を消す。</param>
    public void SetImage(int index, EsReadOnlyBitmap? image)
    {
        if (index < 0 || index >= _items.Count)
        {
            return;
        }

        var item = _items[index];
        var previous = item.Image;
        item.Image = image;
        item.ImageHeight = image is null
            ? ImageWidth
            : ThumbnailPresenter.ResolveImageHeight(ImageWidth, image.Width, image.Height);
        _canvas.UpdateVisibleItem(index);
        _canvas.Invalidate();
        InvalidateMeasure();
        _log.LogImageChanged($"Image[{index}]", previous, image, prefix: _logPrefix);
    }

    /// <summary>項目の名前を差し替える。</summary>
    /// <param name="index">項目の添字。</param>
    /// <param name="caption">新しい名前。</param>
    public void SetCaption(int index, string caption)
    {
        if (index >= 0 && index < _items.Count)
        {
            var previous = _items[index].Caption;
            _items[index].Caption = caption;
            _canvas.UpdateVisibleItem(index);
            ApplyState(index);
            _log.LogSettingChangedTrace(
                $"Caption[{index}]", LogText.ToPreview(previous), LogText.ToPreview(caption), prefix: _logPrefix);
        }
    }

    /// <summary>項目を表示領域へスクロールする。</summary>
    /// <param name="index">項目の添字。</param>
    public void ScrollToIndex(int index)
    {
        var viewportHeight = _scroll.ViewportHeight;
        if (viewportHeight <= 0)
        {
            viewportHeight = ActualHeight;
        }

        if (_canvas.Layout is not { } layout
            || layout.ResolveScrollOffset(index, _scroll.VerticalOffset, viewportHeight) is not { } offsetY)
        {
            return;
        }

        _scroll.ChangeView(null, offsetY, null, disableAnimation: true);
    }

    /// <summary>配置と見た目を解決し直す。</summary>
    public void RefreshLayout()
    {
        _canvas.Invalidate();
        _canvas.RefreshVirtualItems();
    }

    /// <summary>ポインターが移動したときにホバーを切り替える。</summary>
    /// <param name="sender">イベントの発生元。</param>
    /// <param name="e">ポインターのイベント引数。</param>
    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
        => SetHovered(IndexAt(e.GetCurrentPoint(_canvas).Position));

    /// <summary>項目が押されたときに選択を移す。</summary>
    /// <param name="sender">イベントの発生元。</param>
    /// <param name="e">ポインターのイベント引数。</param>
    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!e.GetCurrentPoint(_canvas).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _selection.TrySelect(IndexAt(e.GetCurrentPoint(_canvas).Position), _items.Count);
    }

    /// <summary>項目が 2 回押されたときに通知する。</summary>
    /// <param name="sender">イベントの発生元。</param>
    /// <param name="e">イベントの引数（2 回押し）。</param>
    private void OnDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        var index = IndexAt(e.GetPosition(_canvas));
        if (index < 0 || index >= _items.Count)
        {
            return;
        }

        _selection.TrySelect(index, _items.Count);
        _log.LogItemActivated(index, _items[index].Tag, prefix: _logPrefix);
        ItemActivated?.Invoke(this, new ThumbnailActivatedEventArgs(index, _items[index].Tag));
    }

    /// <summary>位置にある項目の添字を求める。</summary>
    /// <param name="position">項目の面の座標。</param>
    /// <returns>項目の添字。 該当が無い場合は -1。</returns>
    private int IndexAt(Point position)
        => _canvas.Layout?.IndexAt(new EsPoint(position.X, position.Y)) ?? -1;

    /// <summary>ホバー中の項目を切り替える。</summary>
    /// <param name="index">新しい添字。 解除する場合は -1。</param>
    private void SetHovered(int index)
    {
        if (index == _hoveredIndex)
        {
            return;
        }

        var previous = _hoveredIndex;
        _hoveredIndex = index;
        RefreshStates(previous, index);
    }

    /// <summary>指定した項目の見た目を解決し直す。</summary>
    /// <param name="index">項目の添字。 範囲外は無視する。</param>
    private void ApplyState(int index)
    {
        if (_canvas.Layout is not { } layout || index < 0 || index >= _items.Count)
        {
            return;
        }

        var tile = _canvas.GetVisibleTile(index);
        if (tile is null)
        {
            return;
        }

        var item = _items[index];
        var plan = Presentation.ResolveDrawPlan(
            layout, index, item.Caption, _selection.Index, _hoveredIndex, _measureText ??= MeasureText);
        plan = DrawPlanResolver?.Invoke(plan) ?? plan;
        // 帯の色は UI のテーマが決める（要素が解決した文字色と、テーマのアクセント色を使う）
        var highlight = Presentation.Appearance.ResolveHighlightArgb(
            plan.Highlight, ResolveTextColorArgb(tile), ResolveAccentColorArgb());
        tile.Apply(plan, Presentation.Options, highlight);

    }

    /// <summary>折り返した名前の実寸を測る（測定の実装は <see cref="TextMeasure"/> が単一所有する）。</summary>
    /// <param name="text">測る文言。</param>
    /// <param name="maxWidth">折り返す幅（DIP）。</param>
    /// <param name="fontSize">文字サイズ（DIP）。</param>
    /// <param name="isBold">太字で描くかどうか。</param>
    /// <returns>折り返した後の実寸（DIP）。</returns>
    /// <remarks>エンジンを使えない場合は例外をログへ記録して近似値を返す。</remarks>
    private EsSize MeasureText(string text, double maxWidth, double fontSize, bool isBold)
    {
        var size = TextMeasure.MeasureWrapped(text, fontSize, isBold, maxWidth, out var failure);
        if (failure is not null)
        {
            _log.LogMeasureFallback(failure, text.Length, prefix: _logPrefix);
        }

        return size;
    }

    /// <summary>指定した 2 件の見た目を解決し直す（ホバー・選択の切り替え）。</summary>
    /// <param name="first">1 件目の添字。 範囲外は無視する。</param>
    /// <param name="second">2 件目の添字。 範囲外は無視する。</param>
    private void RefreshStates(int first, int second)
    {
        ApplyState(first);
        if (second != first)
        {
            ApplyState(second);
        }
    }

    /// <summary>テーマが切り替わったときに見た目を解決し直す。</summary>
    private void OnThemeChanged()
    {
        _log.LogThemeChanged(IsDarkTheme, prefix: _logPrefix);
        RefreshLayout();
    }

    /// <summary>項目を置く面（配置はコアの計算に従う）。</summary>
    /// <remarks>
    /// <b>配置を自分の計測で解く理由</b>: コントロール側の計測で子の寸法（キャンバスの幅・高さ）を書き換えると、<br/>
    /// 計測の途中で再計測が要求されてレイアウト サイクルになる場合がある。<br/>
    /// スクロールの内容として寸法を返すのは本パネルの役割とし、コントロールは <see cref="Grid"/> の既定の<br/>
    /// 計測・配置（子のスクロールを画面いっぱいに置く）に任せる。
    /// </remarks>
    private sealed partial class ThumbnailCanvas(ThumbnailControl owner) : Panel
    {
        /// <summary>行の高さの作業領域（計測のたびに確保しない）。</summary>
        private double[] _heights = [];
        private readonly Dictionary<int, ThumbnailTile> _visibleTiles = [];
        private readonly List<ThumbnailTile> _tilePool = [];
        private readonly List<int> _removeIndices = [];
        private int _tileReuseCount;

        /// <summary>最後に解決した配置。</summary>
        public ThumbnailLayoutResult? Layout { get; private set; }

        public int VisibleTileCount => _visibleTiles.Count;

        public int VirtualTilePoolCount => _tilePool.Count;

        public int VirtualTileReuseCount => _tileReuseCount;

        /// <summary>配置を無効化する（次の計測で解き直す）。</summary>
        /// <remarks>解き直すまでの間は「未レイアウト」として扱う（古い配置で項目を引かない）。</remarks>
        public void Invalidate()
        {
            Layout = null;
            InvalidateMeasure();
        }

        public void Clear()
        {
            foreach (var tile in _visibleTiles.Values)
            {
                tile.SetImage(null);
                Children.Remove(tile);
                _tilePool.Add(tile);
            }

            _visibleTiles.Clear();
            Layout = null;
            InvalidateMeasure();
        }

        public void RefreshVirtualItems()
        {
            if (Layout is not { } layout)
            {
                return;
            }

            SynchronizeVirtualItems(layout);
        }

        public ThumbnailTile? GetVisibleTile(int index)
            => _visibleTiles.TryGetValue(index, out var tile) ? tile : null;

        public void UpdateVisibleItem(int index)
        {
            if (!_visibleTiles.TryGetValue(index, out var tile)
                || index < 0
                || index >= owner._items.Count)
            {
                return;
            }

            var item = owner._items[index];
            tile.SetContent(item.Image, item.Caption, item.ToolTip, item.Tag);
            owner.ApplyState(index);
        }

        /// <summary>配置を解決して子要素を計測する。</summary>
        /// <param name="availableSize">利用可能なサイズ。</param>
        /// <returns>内容の寸法。</returns>
        protected override Size MeasureOverride(Size availableSize)
        {
            var width = double.IsInfinity(availableSize.Width) || availableSize.Width <= 0
                ? owner.ActualWidth
                : availableSize.Width;

            if (_heights.Length != owner._items.Count)
            {
                _heights = new double[owner._items.Count];
            }

            var heights = _heights;
            for (var i = 0; i < owner._items.Count; i++)
            {
                var image = owner._items[i].Image;
                heights[i] = image is null
                    ? owner.ImageWidth
                    : ThumbnailPresenter.ResolveImageHeight(owner.ImageWidth, image.Width, image.Height);
                owner._items[i].ImageHeight = heights[i];
            }

            var layout = owner.Presentation.ResolveLayout(width, owner.ImageWidth, heights);
            Layout = layout;
            SynchronizeVirtualItems(layout);

            foreach (var pair in _visibleTiles)
            {
                if (pair.Key >= 0 && pair.Key < owner._items.Count)
                {
                    var slot = layout.GetSlot(pair.Key);
                    pair.Value.Measure(new Size(slot.Width, slot.Height));
                }
            }

            return new Size(layout.ContentSize.Width, layout.ContentSize.Height);
        }

        /// <summary>子要素を配置する（内容の座標をそのまま使う）。</summary>
        /// <param name="finalSize">最終的なサイズ。</param>
        /// <returns>配置したサイズ。</returns>
        protected override Size ArrangeOverride(Size finalSize)
        {
            if (Layout is not { } layout)
            {
                return finalSize;
            }

            SynchronizeVirtualItems(layout);

            foreach (var pair in _visibleTiles)
            {
                if (pair.Key >= 0 && pair.Key < owner._items.Count)
                {
                    var slot = layout.GetSlot(pair.Key);
                    pair.Value.Arrange(new Rect(slot.X, slot.Y, slot.Width, slot.Height));
                }
            }

            return finalSize;
        }

        private void SynchronizeVirtualItems(ThumbnailLayoutResult layout)
        {
            if (owner._items.Count == 0)
            {
                foreach (var tile in _visibleTiles.Values)
                {
                    tile.SetImage(null);
                    Children.Remove(tile);
                    _tilePool.Add(tile);
                }

                _visibleTiles.Clear();
                return;
            }

            var visible = layout.GetVisibleRange(owner._scroll.VerticalOffset, owner._scroll.ViewportHeight);
            if (visible.IsEmpty)
            {
                foreach (var tile in _visibleTiles.Values)
                {
                    tile.SetImage(null);
                    Children.Remove(tile);
                    _tilePool.Add(tile);
                }

                _visibleTiles.Clear();
                return;
            }

            var buffer = Math.Max(1, layout.Columns);
            var first = Math.Max(0, visible.First - buffer);
            var last = Math.Min(owner._items.Count - 1, visible.Last + buffer);

            _removeIndices.Clear();
            foreach (var pair in _visibleTiles)
            {
                if (pair.Key < first || pair.Key > last)
                {
                    _removeIndices.Add(pair.Key);
                }
            }

            foreach (var index in _removeIndices)
            {
                var tile = _visibleTiles[index];
                tile.SetImage(null);
                Children.Remove(tile);
                _tilePool.Add(tile);
                _visibleTiles.Remove(index);
            }

            for (var i = first; i <= last; i++)
            {
                if (_visibleTiles.TryGetValue(i, out var tile))
                {
                    UpdateVisibleItem(i, tile);
                    continue;
                }

                var item = owner._items[i];
                tile = _tilePool.Count > 0 ? _tilePool[^1] : null;
                if (tile is not null)
                {
                    _tilePool.RemoveAt(_tilePool.Count - 1);
                    _tileReuseCount++;
                }
                else
                {
                    tile = new ThumbnailTile(item.Image, item.Caption, item.ToolTip, item.Tag);
                }

                tile.SetContent(item.Image, item.Caption, item.ToolTip, item.Tag);
                Children.Add(tile);
                _visibleTiles[i] = tile;
                owner.ApplyState(i);
            }
        }

        private void UpdateVisibleItem(int index, ThumbnailTile tile)
        {
            if (index < 0 || index >= owner._items.Count)
            {
                return;
            }

            var item = owner._items[index];
            tile.SetContent(item.Image, item.Caption, item.ToolTip, item.Tag);
            owner.ApplyState(index);
        }
    }
}
