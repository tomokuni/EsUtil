using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using EsUtil.Platform.Core.Common;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Logging;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.MewUI.Interop;
using EsUtil.Ui.MewUI.Interop.Imaging;
using EsUtil.Ui.MewUI.Thumbnail.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using EsUtil.Feature.Thumbnail.Core.Internal;

namespace EsUtil.Ui.MewUI.Thumbnail;

/// <summary>サムネイル一覧の MewUI 版コントロール（折り返し・下端揃え・スクロール・ホバー・選択）。</summary>
/// <remarks>
/// <b>2 つのページで同じ見た目にする</b>: 枠・影・名前の行・ホバー・並べ方をここ 1 か所に置き、<br/>
/// ページは並べる画像と名前を渡すだけにする。<br/>
/// <br/>
/// <b>並べ方</b>: 列数・行の高さ・下端揃えはコア（<see cref="ThumbnailLayout"/>）が単一所有する。<br/>
/// <b>見た目</b>: 色・影・名前の体裁は提示層（<see cref="ThumbnailPresenter"/>）が単一所有する。<br/>
/// <b>本クラスが持つもの</b>: スクロール・入力の受付・要素の配置だけである。<br/>
/// <br/>
/// <b>MewUI の <c>ScrollViewer</c> は sealed のため継承できない</b>（AvaloniaUI 版との差）。<br/>
/// 本クラスは <see cref="Panel"/> を継承し、内側のスクロールと内容を子として持つ。
/// </remarks>
public sealed class ThumbnailControl : Panel
{
    /// <summary>内容を並べるパネル（配置の結果を子へ割り当てる）。</summary>
    private readonly ThumbnailContent _content;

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

    /// <summary>直前の描画で使った明暗（テーマの切り替えを 1 度だけ記録するために持つ）。</summary>
    private bool _appliedDarkTheme;

    /// <summary>明暗を使った描画がまだ無いかどうか。</summary>
    private bool _themeApplied;

    /// <summary>ログの出力先（未設定は <see cref="NullLogger"/>）。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>ログの接頭辞（未設定は null。 既定値は定義クラスが持つ）。</summary>
    private string? _logPrefix;

    /// <summary>サムネイル一覧のコントロールを生成する。</summary>
    public ThumbnailControl()
    {
        Presentation = new ThumbnailPresenter();
        _content = new ThumbnailContent(this);
        _scroll = new ScrollViewer().Content(_content);
        _scroll.ScrollChanged += () =>
        {
            _content.RefreshVirtualItems();
            ScrollChanged?.Invoke(this, EventArgs.Empty);
        };
        Add(_scroll);

        _selection.Changed += (_, e) =>
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);

            // 変更前と変更後の両方を描き直す（前の項目に選択の見た目が残らないようにする）
            RefreshStates(e.PreviousIndex, e.Index);
        };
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
    /// <value>ダークの場合は true。 アプリの初期化前は false。</value>
    /// <remarks>
    /// <b>テーマはフレームワークが決める</b>: <c>Application.Current.Theme</c> をそのまま読む<br/>
    /// （ホストが明暗を指定する必要はない）。 明暗は描画のたびに読み直すため、<br/>
    /// テーマが切り替われば配色も追随する（<c>Application.Current</c> は <c>Application.Run</c> より前は例外のため、<br/>
    /// <c>IsRunning</c> で判定する）。
    /// </remarks>
    private static bool IsDarkTheme => Application.IsRunning && Application.Current.Theme.IsDark;

    /// <summary>MewUI の色を <c>0xAARRGGBB</c> にする。</summary>
    /// <param name="color">色。</param>
    /// <returns>色（<c>0xAARRGGBB</c>）。</returns>
    private static uint ToArgb(Color color) => color.ToPackedArgb();

    /// <summary>画像の幅（DIP）を取得または設定する。</summary>
    /// <value>表示モードの一辺。 0 以下の指定は既定の下限へ引き上げる。</value>
    public double ImageWidth
    {
        get;
        set
        {
            if (field.Equals(value))
            {
                return;
            }

            var previous = field;
            field = value;
            _log.LogSettingChangedTrace(nameof(ImageWidth), NumberText.Format(previous), NumberText.Format(value), prefix: _logPrefix);
            RefreshLayout();
        }
    } = 96;

    /// <summary>項目数を取得する。</summary>
    public int ItemCount => _items.Count;

    /// <summary>現在保持する可視要素数（テスト用）。</summary>
    internal int VirtualItemCount => _content.VisibleTileCount;

    /// <summary>再利用待ちの要素数（テスト用）。</summary>
    internal int VirtualTilePoolCount => _content.VirtualTilePoolCount;

    /// <summary>プールから再利用した要素数（テスト用）。</summary>
    internal int VirtualTileReuseCount => _content.VirtualTileReuseCount;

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
        => _content.Layout?.GetVisibleRange(_scroll.VerticalOffset, _scroll.ViewportHeight) ?? ThumbnailRange.Empty;

    /// <summary>項目の外枠の矩形（内容の座標）を取得する。</summary>
    /// <param name="index">項目の添字。</param>
    /// <returns>外枠の矩形。 未レイアウト・範囲外の場合は空の矩形。</returns>
    /// <remarks>表示の優先度（見えている項目を先に生成する）の計算に使う。</remarks>
    public EsRect GetSlotBounds(int index) => _content.Layout?.GetSlot(index) ?? EsRect.Empty;

    /// <summary>一覧を空にする。</summary>
    public void ClearItems()
    {
        var previous = _items.Count;
        _hoveredIndex = -1;
        _selection.TryClear();
        _items.Clear();
        _content.Clear();
        _log.LogItemCountChanged(previous, 0, prefix: _logPrefix);
    }

    /// <summary>項目の添字を取得する（押下位置の項目を求める）。</summary>
    /// <param name="position">内容パネルの座標（DIP）。</param>
    /// <remarks>
    /// <b>項目の無い領域の押下は選択を解除する</b>: タイルにだけ押下の処理を繋ぐと、一覧の背景を
    /// 押しても選択が残る（実測）。 当たり判定はコア（<see cref="ThumbnailLayoutResult.IndexAt"/>）が
    /// 単一所有する。
    /// </remarks>
    private void SelectAt(EsPoint position) => _selection.TrySelect(
        _content.Layout?.IndexAt(position) ?? -1, _items.Count);

    /// <summary>項目を 1 件追加する。</summary>
    /// <param name="image">表示する画像。 null の場合は画像を描かない（代替画像を渡す）。</param>
    /// <param name="caption">サムネイルの下へ表示する名前。</param>
    /// <param name="toolTip">ツールヒント。 null または空の場合は表示しない。</param>
    /// <param name="tag">2 回押しの通知へ渡す任意の値。</param>
    /// <returns>追加した項目の添字。</returns>
    public int Add(
        EsReadOnlyBitmap? image, string caption, string? toolTip = null, object? tag = null)
    {
        var index = _items.Count;
        _items.Add(new ThumbnailItem(image, caption, toolTip, tag));
        _content.InvalidateMeasure();
        _log.LogItemCountChanged(index, _items.Count, prefix: _logPrefix);
        return index;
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
        _content.UpdateVisibleItem(index);
        _content.InvalidateMeasure();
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
            _content.UpdateVisibleItem(index);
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
            viewportHeight = Bounds.Height;
        }

        if (_content.Layout is not { } layout
            || layout.ResolveScrollOffset(index, _scroll.VerticalOffset, viewportHeight) is not { } offsetY)
        {
            return;
        }

        _scroll.SetScrollOffsets(_scroll.HorizontalOffset, offsetY);
    }

    /// <summary>配置と見た目を解決し直す。</summary>
    public void RefreshLayout()
    {
        _content.InvalidateMeasure();
        _content.RefreshVirtualItems();
    }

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
    internal void ApplyState(int index)
    {
        if (_content.Layout is not { } layout || index < 0 || index >= _items.Count)
        {
            return;
        }

        var tile = _content.GetVisibleTile(index);
        if (tile is null)
        {
            return;
        }

        var item = _items[index];
        var isDark = IsDarkTheme;

        // テーマはフレームワークが切り替える（本コントロールは通知を受けないため、
        // 明暗を使った描画のたびに比べ、変わったときだけ記録する）
        if (!_themeApplied || _appliedDarkTheme != isDark)
        {
            _themeApplied = true;
            _appliedDarkTheme = isDark;
            _log.LogThemeChanged(isDark, prefix: _logPrefix);
        }

        var plan = Presentation.ResolveDrawPlan(
            layout, index, item.Caption, _selection.Index, _hoveredIndex, MeasureText);
        plan = DrawPlanResolver?.Invoke(plan) ?? plan;

        // 帯の色は UI のテーマが決める（文字色・アクセント色は MewUI のパレットから取る）
        var highlight = 0u;
        if (Application.IsRunning)
        {
            var palette = Application.Current.Theme.Palette;
            highlight = Presentation.Appearance.ResolveHighlightArgb(
                plan.Highlight, ToArgb(palette.WindowText), ToArgb(palette.Accent));
        }
        tile.Apply(plan, Presentation.Options, highlight);

    }

    /// <summary>折り返した名前の実寸を測る（測定の実装は <see cref="TextMeasure"/> が単一所有する）。</summary>
    /// <param name="text">測る文言。</param>
    /// <param name="maxWidth">折り返す幅（DIP）。</param>
    /// <param name="fontSize">文字サイズ（DIP）。</param>
    /// <param name="isBold">太字で描くかどうか。</param>
    /// <returns>折り返した後の実寸（DIP）。</returns>
    private static EsSize MeasureText(string text, double maxWidth, double fontSize, bool isBold)
        => TextMeasure.MeasureWrapped(text, fontSize, isBold, maxWidth);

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

    /// <summary>項目の2回押しを親コントロールのイベントへ通知する。</summary>
    private void ActivateItem(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return;
        }

        ItemActivated?.Invoke(this, new ThumbnailActivatedEventArgs(index, _items[index].Tag));
    }

    /// <summary>内側のスクロールを計測する。</summary>
    /// <param name="availableSize">親から提示された利用可能サイズ。</param>
    /// <returns>一覧の寸法（与えられた領域いっぱい）。</returns>
    /// <remarks>
    /// <b>子は自動で計測されない</b>: MewUI の <see cref="Panel"/> は子の計測・配置を持たないため、<br/>
    /// 本クラスが内側のスクロールを明示的に計測する（これが無いとスクロールは大きさ 0 のまま描かれない）。
    /// </remarks>
    protected override Size MeasureContent(Size availableSize)
    {
        _scroll.Measure(availableSize);

        return double.IsInfinity(availableSize.Width) || double.IsInfinity(availableSize.Height)
            ? _scroll.DesiredSize
            : availableSize;
    }

    /// <summary>内側のスクロールを領域いっぱいに配置する。</summary>
    /// <param name="bounds">本コントロールへ割り当てられた矩形（ウィンドウ絶対座標・DIP）。</param>
    protected override void ArrangeContent(Rect bounds) => _scroll.Arrange(bounds);

    /// <summary>項目を並べる内容パネル（配置はコアの計算に従う）。</summary>
    private sealed class ThumbnailContent(ThumbnailControl owner) : Panel
    {
        private readonly Dictionary<int, ThumbnailTile> _visibleTiles = [];
        private readonly List<ThumbnailTile> _tilePool = [];
        private readonly List<int> _removeIndices = [];
        private double[] _heights = [];
        private int _tileReuseCount;

        /// <summary>最後に解決した配置。</summary>
        public ThumbnailLayoutResult? Layout { get; private set; }

        public int VisibleTileCount => _visibleTiles.Count;

        public int VirtualTilePoolCount => _tilePool.Count;

        public int VirtualTileReuseCount => _tileReuseCount;

        public new void Clear()
        {
            foreach (var tile in _visibleTiles.Values)
            {
                tile.SetImage(null);
                Remove(tile);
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
            tile.VirtualIndex = index;
            tile.SetContent(item.Image, item.Caption, item.ToolTip, item.Tag);
            owner.ApplyState(index);
        }

        /// <summary>子要素を計測する（配置を解決し、子の大きさを決める）。</summary>
        /// <param name="availableSize">利用可能なサイズ。</param>
        /// <returns>内容の寸法。</returns>
        protected override Size MeasureContent(Size availableSize)
        {
            var width = double.IsInfinity(availableSize.Width) || availableSize.Width <= 0
                ? owner.Bounds.Size.Width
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

            return new Size(layout.ContentSize.Width, layout.ContentSize.Height);
        }

        /// <summary>子要素を配置する。</summary>
        /// <param name="bounds">本要素へ割り当てられた矩形（ウィンドウ絶対座標・DIP）。</param>
        /// <remarks>MewUI の <c>Arrange</c> はウィンドウ絶対座標を受け取るため、内容の座標に親の絶対座標を加算する。</remarks>
        protected override void ArrangeContent(Rect bounds)
        {
            if (Layout is not { } layout)
            {
                return;
            }

            SynchronizeVirtualItems(layout);

            foreach (var pair in _visibleTiles)
            {
                if (pair.Key >= 0 && pair.Key < owner._items.Count)
                {
                    var slot = layout.GetSlot(pair.Key);
                    pair.Value.Arrange(new Rect(bounds.X + slot.X, bounds.Y + slot.Y, slot.Width, slot.Height));
                }
            }
        }

        private void SynchronizeVirtualItems(ThumbnailLayoutResult layout)
        {
            if (owner._items.Count == 0)
            {
                foreach (var tile in _visibleTiles.Values)
                {
                    tile.SetImage(null);
                    Remove(tile);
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
                    Remove(tile);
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
                Remove(tile);
                _tilePool.Add(tile);
                _visibleTiles.Remove(index);
            }

            for (var i = first; i <= last; i++)
            {
                if (_visibleTiles.TryGetValue(i, out var tile))
                {
                    UpdateVisibleTile(i, tile);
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
                    ConfigureVirtualTile(tile);
                }

                tile.VirtualIndex = i;
                tile.SetContent(item.Image, item.Caption, item.ToolTip, item.Tag);
                Add(tile);
                _visibleTiles[i] = tile;
                owner.ApplyState(i);
            }
        }

        private void UpdateVisibleTile(int index, ThumbnailTile tile)
        {
            if (index < 0 || index >= owner._items.Count)
            {
                return;
            }

            var item = owner._items[index];
            tile.VirtualIndex = index;
            tile.SetContent(item.Image, item.Caption, item.ToolTip, item.Tag);
            owner.ApplyState(index);
        }

        private void ConfigureVirtualTile(ThumbnailTile tile)
        {
            tile.MouseEnter += _ => owner.SetHovered(tile.VirtualIndex);
            tile.MouseLeave += _ => owner.SetHovered(-1);
            tile.MouseDown += _ => owner._selection.TrySelect(tile.VirtualIndex, owner._items.Count);
            tile.MouseDoubleClick += _ =>
            {
                var index = tile.VirtualIndex;
                if (index < 0 || index >= owner._items.Count)
                {
                    return;
                }

                owner._selection.TrySelect(index, owner._items.Count);
                owner._log.LogItemActivated(index, owner._items[index].Tag, prefix: owner.LogPrefix);
                owner.ActivateItem(index);
            };
        }

        /// <summary>内容パネルが押されたときに選択を移す（項目の無い領域なら解除する）。</summary>
        /// <param name="e">マウスのイベント引数。</param>
        /// <remarks>
        /// <b>項目の無い領域も受ける</b>: タイルだけが押下を受けると、一覧の背景を押しても選択が
        /// 残る（実測）。 当たり判定は内容パネルが持ち、項目の上でも同じ経路で選択する。
        /// </remarks>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (!e.LeftButton)
            {
                return;
            }

            var position = e.GetPosition(this);
            owner.SelectAt(new EsPoint(position.X, position.Y));
        }
    }
}
