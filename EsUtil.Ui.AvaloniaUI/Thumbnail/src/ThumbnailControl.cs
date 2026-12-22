using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using EsUtil.Platform.Core.Common;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Logging;
using EsUtil.Ui.AvaloniaUI.Interop;
using EsUtil.Ui.AvaloniaUI.Interop.Imaging;
using EsUtil.Ui.AvaloniaUI.Thumbnail.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Ui.AvaloniaUI.Thumbnail;

/// <summary>サムネイル一覧の Avalonia UI 版コントロール（折り返し・下端揃え・スクロール・ホバー・選択）。</summary>
/// <remarks>
/// <b>2 つのページで同じ見た目にする</b>: 枠・影・名前の行・ホバー・並べ方をここ 1 か所に置き、<br/>
/// ページは並べる画像と名前を渡すだけにする。<br/>
/// <br/>
/// <b>並べ方</b>: 列数・行の高さ・下端揃えはコア（<see cref="ThumbnailLayout"/>）が単一所有する。<br/>
/// <b>見た目</b>: 色・影・名前の体裁は提示層（<see cref="ThumbnailPresenter"/>）が単一所有する。<br/>
/// <b>本クラスが持つもの</b>: 入力の受付（ホバー・選択・2 回押し）・スクロール・要素の配置だけである。<br/>
/// <br/>
/// <b>位置の判定</b>: ポインターの位置から項目を決める（子要素のヒット テストに依存しない）。<br/>
/// ホバー帯は項目の外枠いっぱいであり、隣り合う項目の間に隙間は生じない。
/// </remarks>
public sealed class ThumbnailControl : ScrollViewer
{
    /// <summary>テーマの適用に使う型を取得する。</summary>
    /// <value><see cref="ScrollViewer"/>。 派生クラスでも標準のテンプレート（スクロール バー・内容の表示）を使う。</value>
    /// <remarks>
    /// 上書きしないと<b>派生クラス自身の型でテーマを探し</b>、テンプレートが見つからないため内容が表示されず、
    /// スクロールもできない（<c>Extent</c> / <c>Viewport</c> が 0 のままになる）。
    /// </remarks>
    protected override Type StyleKeyOverride => typeof(ScrollViewer);

    /// <summary>項目を並べるパネル。</summary>
    private readonly ThumbnailPanel _panel;

    /// <summary>ホバー中の項目の添字。</summary>
    private int _hoveredIndex = -1;

    /// <summary>選択中の添字（コアの選択が単一所有する）。</summary>
    private readonly ThumbnailSelection _selection = new();

    /// <summary>ログの出力先（未設定は <see cref="NullLogger"/>）。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>ログの接頭辞（未設定は null。 既定値は定義クラスが持つ）。</summary>
    private string? _logPrefix;

    /// <summary>サムネイル一覧のコントロールを生成する。</summary>
    public ThumbnailControl()
    {
        Presentation = new ThumbnailPresenter();
        _panel = new ThumbnailPanel(this)
        {
            // 入力は位置から判定するため、余白もヒット テストの対象にする
            Background = Brushes.Transparent,
        };

        Content = _panel;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto;

        _panel.PointerMoved += OnPointerMoved;
        _panel.PointerExited += OnPointerExited;
        _panel.PointerPressed += OnPointerPressed;
        _panel.DoubleTapped += OnDoubleTapped;

        // 基底の ScrollChanged は引数がフレームワーク固有の型であるため、独自の ScrollChanged（他の UI と同じ EventHandler）へ中継する
        ((ScrollViewer)this).ScrollChanged += (_, _) => ScrollChanged?.Invoke(this, EventArgs.Empty);

        // テーマはフレームワークが切り替える（明暗で色が変わるため、切り替わったら解決し直す）
        ActualThemeVariantChanged += (_, _) => OnThemeChanged();

        _selection.Changed += (_, e) =>
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);

            // 変更前と変更後の両方を描き直す（前の項目に選択の見た目が残らないようにする）
            RefreshStates(e.PreviousIndex, e.Index);
        };
    }

    /// <summary>選択中の添字が変わったときに発生する。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>項目が 2 回押されたときに発生する。</summary>
    public event EventHandler<ThumbnailActivatedEventArgs>? ItemActivated;

    /// <summary>一覧がスクロールされたときに発生する。</summary>
    /// <remarks>
    /// 基底の <see cref="ScrollViewer.ScrollChanged"/>（引数が <c>ScrollChangedEventArgs</c>）を隠し、
    /// 他の UI 版と同じ <see cref="EventHandler"/> で通知する。
    /// </remarks>
    public new event EventHandler? ScrollChanged;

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
            ThumbnailLogMessage.Prefix = string.IsNullOrWhiteSpace(value) ? ThumbnailLogMessage.DefaultPrefix : value;
            Presentation.LogPrefix = value;
            _selection.LogPrefix = value;
        }
    }

    /// <summary>計算に必要な設定を取得または設定する。</summary>
    /// <value>設定。 既定は <see cref="ThumbnailOptions.Default"/>。</value>
    /// <remarks>変更後は配置を解決し直す（<see cref="RefreshLayout"/>）。</remarks>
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
    /// <b>テーマはフレームワークが決める</b>: <see cref="StyledElement.ActualThemeVariant"/> をそのまま読む<br/>
    /// （ホストが明暗を指定する必要はない）。 テーマが切り替わると <c>ActualThemeVariantChanged</c> が届き、<br/>
    /// 本コントロールが自動で見た目を解決し直す（<see cref="RefreshLayout"/>）。
    /// </remarks>
    private bool IsDarkTheme => ThemeVariant.Dark.Equals(ActualThemeVariant);

    /// <summary>画像の幅（DIP）を取得または設定する。</summary>
    /// <value>表示モードの一辺。 0 以下の指定は既定の下限へ引き上げる。</value>
    /// <remarks>この値は全項目に共通である（表示モードで切り替える）。 変更後は <see cref="RefreshLayout"/> を呼ぶ。</remarks>
    public double ImageWidth
    {
        get => _panel.ImageWidth;
        set
        {
            if (_panel.ImageWidth.Equals(value))
            {
                return;
            }

            var previous = _panel.ImageWidth;
            _panel.ImageWidth = value;
            _log.LogSettingChangedTrace(nameof(ImageWidth), NumberText.Format(previous), NumberText.Format(value));
            _panel.InvalidateMeasure();
        }
    }

    /// <summary>項目数を取得する。</summary>
    public int ItemCount => _panel.Items.Count;

    /// <summary>選択中の添字を取得または設定する。</summary>
    /// <value>項目の添字。 選択が無い場合は -1。</value>
    public int SelectedIndex
    {
        get => _selection.Index;
        set => _selection.TrySelect(value, _panel.Items.Count);
    }

    /// <summary>見えている項目の範囲を取得する。</summary>
    /// <value>ビューポートと交差する項目の範囲。 項目が無い場合は空。</value>
    public ThumbnailRange VisibleRange
        => _panel.Layout?.GetVisibleRange(Offset.Y, Viewport.Height) ?? ThumbnailRange.Empty;

    /// <summary>項目の外枠の矩形（内容の座標）を取得する。</summary>
    /// <param name="index">項目の添字。</param>
    /// <returns>外枠の矩形。 未レイアウト・範囲外の場合は空の矩形。</returns>
    /// <remarks>表示の優先度（見えている項目を先に生成する）の計算に使う。</remarks>
    public EsRect GetSlotBounds(int index) => _panel.Layout?.GetSlot(index) ?? EsRect.Empty;

    /// <summary>一覧を空にする。</summary>
    public void ClearItems()
    {
        var previous = _panel.Items.Count;
        _hoveredIndex = -1;
        _selection.TryClear();
        _panel.Clear();
        _log.LogItemCountChanged(previous, 0);
    }

    /// <summary>サムネイルを 1 件追加する。</summary>
    /// <param name="image">表示する画像。 null の場合は画像を描かない（代替画像を渡す）。</param>
    /// <param name="caption">サムネイルの下へ表示する名前。</param>
    /// <param name="toolTip">ツールヒント。 null または空の場合は表示しない。</param>
    /// <param name="tag">2 回押しの通知へ渡す任意の値。</param>
    /// <returns>追加した項目の添字。</returns>
    public int Add(EsReadOnlyBitmap? image, string caption, string? toolTip = null, object? tag = null)
    {
        var tile = new ThumbnailTile(image, caption, toolTip, tag)
        {
            ImageWidth = ImageWidth,
        };
        var previous = _panel.Items.Count;
        _panel.Add(tile);
        ApplyState(_panel.Items.Count - 1);
        _log.LogItemCountChanged(previous, _panel.Items.Count);
        return _panel.Items.Count - 1;
    }

    /// <summary>項目の画像を差し替える。</summary>
    /// <param name="index">項目の添字。</param>
    /// <param name="image">新しい画像。 null の場合は画像を消す。</param>
    public void SetImage(int index, EsReadOnlyBitmap? image)
    {
        if (index < 0 || index >= _panel.Items.Count)
        {
            return;
        }

        var tile = _panel.Items[index];
        var previous = tile.CurrentImage;
        tile.SetImage(image);
        _panel.InvalidateMeasure();
        _log.LogImageChanged($"Image[{index}]", previous, image);
    }

    /// <summary>項目の名前を差し替える。</summary>
    /// <param name="index">項目の添字。</param>
    /// <param name="caption">新しい名前。</param>
    public void SetCaption(int index, string caption)
    {
        if (index < 0 || index >= _panel.Items.Count)
        {
            return;
        }

        var previous = _panel.Items[index].Caption;
        _panel.Items[index].SetCaption(caption);
        ApplyState(index);
        _log.LogSettingChangedTrace(
            $"Caption[{index}]", LogText.ToPreview(previous), LogText.ToPreview(caption));
    }

    /// <summary>項目を表示領域へスクロールする。</summary>
    /// <param name="index">項目の添字。</param>
    public void ScrollToIndex(int index)
    {
        if (_panel.Layout is not { } layout
            || layout.ResolveScrollOffset(index, Offset.Y, Viewport.Height) is not { } offsetY)
        {
            return;
        }

        Offset = new Vector(Offset.X, offsetY);
    }

    /// <summary>配置と見た目を解決し直す。</summary>
    /// <remarks>設定・外観・表示モードを変えた後に呼ぶ。</remarks>
    public void RefreshLayout()
    {
        _panel.InvalidateMeasure();
        foreach (var tile in _panel.Items)
        {
            tile.InvalidateMeasure();
        }
    }

    /// <summary>ポインターが項目の上を移動したときにホバーを切り替える。</summary>
    /// <param name="sender">イベントの発生元。</param>
    /// <param name="e">ポインターのイベント引数。</param>
    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        var position = e.GetPosition(_panel);
        var index = _panel.IndexAt(position);
        if (index == _hoveredIndex)
        {
            return;
        }

        var previous = _hoveredIndex;
        _hoveredIndex = index;
        RefreshStates(previous, index);
    }

    /// <summary>ポインターが一覧の外へ出たときにホバーを解除する。</summary>
    /// <param name="sender">イベントの発生元。</param>
    /// <param name="e">ポインターのイベント引数。</param>
    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        var previous = _hoveredIndex;
        _hoveredIndex = -1;
        RefreshStates(previous, -1);
    }

    /// <summary>項目が押されたときに選択を移す。</summary>
    /// <param name="sender">イベントの発生元。</param>
    /// <param name="e">ポインターのイベント引数。</param>
    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(_panel).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _selection.TrySelect(_panel.IndexAt(e.GetPosition(_panel)), _panel.Items.Count);
    }

    /// <summary>項目が 2 回押されたときに通知する。</summary>
    /// <param name="sender">イベントの発生元。</param>
    /// <param name="e">イベントの引数（2 回押し）。</param>
    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        var index = _panel.IndexAt(e.GetPosition(_panel));
        if (index < 0 || index >= _panel.Items.Count)
        {
            return;
        }

        _selection.TrySelect(index, _panel.Items.Count);
        _log.LogItemActivated(index, _panel.Items[index].Tag);
        ItemActivated?.Invoke(this, new ThumbnailActivatedEventArgs(index, _panel.Items[index].Tag));
    }

    /// <summary>指定した項目の見た目を解決し直す。</summary>
    /// <param name="index">項目の添字。 範囲外は無視する。</param>
    private void ApplyState(int index)
    {
        if (_panel.Layout is not { } layout || index < 0 || index >= _panel.Items.Count)
        {
            return;
        }

        var tile = _panel.Items[index];
        var plan = Presentation.ResolveDrawPlan(
            layout, index, tile.Caption, _selection.Index, _hoveredIndex, MeasureText);
        plan = DrawPlanResolver?.Invoke(plan) ?? plan;

        // 帯の色は UI のテーマが決める（文字色はラベルが継承している実効値、アクセントはテーマの資源）
        var highlight = Presentation.Appearance.ResolveHighlightArgb(
            plan.Highlight, ResolveTextColorArgb(), ResolveAccentColorArgb());

        tile.Apply(plan, Presentation.Options, highlight);
    }

    /// <summary>テーマが決めた文字色を <c>0xAARRGGBB</c> で取得する。</summary>
    /// <returns>文字色（解決できない場合は 0）。</returns>
    /// <remarks>ラベルは文字色を継承しているため、その実効値を読む（テーマの切替に自動で追随する）。</remarks>
    private uint ResolveTextColorArgb()
    {
        if (_panel.Items.Count > 0 && _panel.Items[0].LabelForeground is { } brush)
        {
            return ToArgb(brush);
        }

        return 0u;
    }

    /// <summary>テーマが決めたアクセント色を <c>0xAARRGGBB</c> で取得する。</summary>
    /// <returns>アクセント色（解決できない場合は 0）。</returns>
    /// <remarks>
    /// 資源の名前はテーマ（Fluent 等）ごとに異なるため、名前で引かずに<b>プラットフォームが解決した値</b>を読む<br/>
    /// （OS のアクセント色。 利用者がアクセント色を変えれば <c>ColorValuesChanged</c> で再描画される）。
    /// </remarks>
    private static uint ResolveAccentColorArgb()
        => Application.Current?.PlatformSettings?.GetColorValues().AccentColor1 is { } accent ? ToArgb(accent) : 0u;

    /// <summary>色を <c>0xAARRGGBB</c> にする。</summary>
    /// <param name="color">色。</param>
    /// <returns>色（<c>0xAARRGGBB</c>）。</returns>
    private static uint ToArgb(Color color)
        => color.ToPackedArgb();

    /// <summary>ブラシの色を <c>0xAARRGGBB</c> にする。</summary>
    /// <param name="brush">ブラシ。</param>
    /// <returns>色（<c>0xAARRGGBB</c>）。</returns>
    private static uint ToArgb(IBrush brush)
    {
        var color = brush is ISolidColorBrush solid ? solid.Color : Colors.Gray;
        return color.ToPackedArgb();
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

    /// <summary>テーマが切り替わったときに見た目を解決し直す。</summary>
    private void OnThemeChanged()
    {
        _log.LogThemeChanged(IsDarkTheme);
        RefreshLayout();
    }

    /// <summary>項目を並べるパネル（配置はコアの計算に従う）。</summary>
    private sealed class ThumbnailPanel(ThumbnailControl owner) : Panel
    {
        /// <summary>並べた項目（並び順）。</summary>
        private readonly List<ThumbnailTile> _items = [];

        /// <summary>並べた項目（並び順）を取得する。</summary>
        public List<ThumbnailTile> Items => _items;

        /// <summary>画像の幅（DIP）を取得または設定する。</summary>
        public double ImageWidth { get; set; } = 96;

        /// <summary>最後に解決した配置。</summary>
        public ThumbnailLayoutResult? Layout { get; private set; }

        /// <summary>一覧を空にする。</summary>
        public void Clear()
        {
            _items.Clear();
            Children.Clear();
            Layout = null;
            InvalidateMeasure();
        }

        /// <summary>項目を追加する。</summary>
        /// <param name="tile">項目の要素。</param>
        public void Add(ThumbnailTile tile)
        {
            _items.Add(tile);
            Children.Add(tile);
            InvalidateMeasure();
        }

        /// <summary>位置にある項目の添字を求める。</summary>
        /// <param name="position">パネルの座標。</param>
        /// <returns>項目の添字。 該当が無い場合は -1。</returns>
        public int IndexAt(Point position)
            => Layout?.IndexAt(new EsUtil.Platform.Core.Geometry.EsPoint(position.X, position.Y)) ?? -1;

        /// <summary>配置を解決して子要素を計測する。</summary>
        /// <param name="availableSize">利用可能なサイズ。</param>
        /// <returns>内容の寸法。</returns>
        protected override Size MeasureOverride(Size availableSize)
        {
            var width = double.IsInfinity(availableSize.Width) ? Bounds.Width : availableSize.Width;
            var heights = new double[_items.Count];
            for (var i = 0; i < _items.Count; i++)
            {
                _items[i].ImageWidth = ImageWidth;
                heights[i] = _items[i].ImageHeight;
            }

            var layout = owner.Presentation.ResolveLayout(width, ImageWidth, heights);
            Layout = layout;

            for (var i = 0; i < _items.Count; i++)
            {
                var slot = layout.GetSlot(i);

                // 見た目は計測の前に適用する（配置で子の計測を無効化するとレイアウト サイクルになる）
                owner.ApplyState(i);
                _items[i].Measure(new Size(slot.Width, slot.Height));
            }

            return new Size(layout.ContentSize.Width, layout.ContentSize.Height);
        }

        /// <summary>子要素を配置する。</summary>
        /// <param name="finalSize">最終的なサイズ。</param>
        /// <returns>配置したサイズ。</returns>
        protected override Size ArrangeOverride(Size finalSize)
        {
            if (Layout is not { } layout)
            {
                return finalSize;
            }

            for (var i = 0; i < _items.Count; i++)
            {
                var slot = layout.GetSlot(i);
                _items[i].Arrange(new Rect(slot.X, slot.Y, slot.Width, slot.Height));
            }

            return finalSize;
        }
    }
}
