using System.ComponentModel;
using System.Drawing.Drawing2D;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Logging;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinForms.Interop.Imaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Ui.WinForms.Thumbnail;

/// <summary>サムネイル一覧の WinForms 版コントロール（折り返し・下端揃え・スクロール・ホバー・選択）。</summary>
/// <remarks>
/// <b>2 つのページで同じ見た目にする</b>: 枠・影・名前の行・ホバー・並べ方をここ 1 か所に置き、<br/>
/// ページは並べる画像と名前を渡すだけにする。<br/>
/// <br/>
/// <b>並べ方</b>: 列数・行の高さ・下端揃えはコア（<see cref="ThumbnailLayout"/>）が単一所有する。<br/>
/// <b>見た目</b>: 色・影・名前の体裁は提示層（<see cref="ThumbnailPresenter"/>）が単一所有する。<br/>
/// <b>本クラスが持つもの</b>: 描画 API の呼び出し（GDI+）・入力の受付・スクロールだけである。<br/>
/// <br/>
/// <b>画像の所有権</b>: <see cref="Add"/> と <see cref="SetImage"/> へ渡した画像は本コントロールが所有し、<br/>
/// 差し替え・<see cref="ClearItems"/>・破棄のときに解放する（呼び出し側で破棄しない）。
/// </remarks>
public sealed class ThumbnailControl : ScrollableControl
{
    /// <summary>並べる項目。</summary>
    private readonly List<Item> _items = [];

    /// <summary>選択（単一選択の規則はコアが単一所有する）。</summary>
    private readonly ThumbnailSelection _selection = new();

    /// <summary>ツールヒント。</summary>
    private readonly ToolTip _toolTip = new();

    /// <summary>提示層（設定・外観・描画計画の解決）。</summary>
    private readonly ThumbnailPresenter _presenter = new();

    /// <summary>ホバー中の添字。</summary>
    private int _hoveredIndex = -1;

    /// <summary>最後に解決した配置（無効な場合は null）。</summary>
    private ThumbnailLayoutResult? _layout;

    /// <summary>描画に使うフォントのキャッシュ（キーは「pt の 1/100 単位の大きさ + 太字か」）。</summary>
    /// <remarks>
    /// <see cref="Font"/> の生成は 1 件ごとに GDI+ のオブジェクトを作るため、項目数に比例した費用になる。
    /// 同じ大きさ・太さのフォントは使い回す（破棄は <see cref="Dispose(bool)"/> が行う）。
    /// </remarks>
    private readonly Dictionary<(int Size, bool Bold), Font> _fonts = [];

    /// <summary>描画に使うブラシのキャッシュ（キーは色）。</summary>
    /// <remarks>影の帯は濃さごとに色が変わるため、同じ描画の中で同じ色が何度も現れる（辺と隅）。 使い回す。</remarks>
    private readonly Dictionary<uint, SolidBrush> _brushes = [];

    /// <summary>ログの出力先（未設定は <see cref="NullLogger"/>）。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>ログの接頭辞（未設定は null。 既定値は定義クラスが持つ）。</summary>
    private string? _logPrefix;

    /// <summary>サムネイル一覧のコントロールを生成する。</summary>
    public ThumbnailControl()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor,
            true);

        AutoScroll = true;
        BackColor = SystemColors.Window;
        _selection.Changed += (_, _) =>
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        };
    }

    /// <summary>選択中の添字が変わったときに発生する。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>項目が 2 回押されたときに発生する。</summary>
    public event EventHandler<ThumbnailActivatedEventArgs>? ItemActivated;

    /// <summary>ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定すると <see cref="NullLogger"/> になる。</value>
    /// <remarks>
    /// 設定・外観の変更は提示層が記録し、選択の変更はコア（<see cref="ThumbnailSelection"/>）が記録する。<br/>
    /// 本コントロールは画像と項目数の変更を記録するため、同じロガーを両者へ渡す。
    /// </remarks>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ILogger Log
    {
        get => _log;
        set
        {
            _log = value ?? NullLogger.Instance;
            _presenter.Log = _log;
            _selection.Log = _log;
        }
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞（例: <c>[Thumbnail]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    /// <remarks>
    /// 本コントロールのログ定義（<see cref="ThumbnailLogMessage"/>）の接頭辞を設定し、<br/>
    /// 機能アセンブリのログ定義（コアと提示層で共有）へ適用する（全層のログが同じ接頭辞になる）。
    /// </remarks>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
            ThumbnailLogMessage.Prefix = string.IsNullOrWhiteSpace(value) ? ThumbnailLogMessage.DefaultPrefix : value;
            _presenter.LogPrefix = value;
            _selection.LogPrefix = value;
        }
    }

    /// <summary>提示層（設定・外観・描画計画の解決）を取得する。</summary>
    /// <value>本コントロールが使う提示層。 ロガーと接頭辞は本コントロールから伝搬する。</value>
    /// <remarks>設定と外観は <see cref="Options"/> / <see cref="Appearance"/> を通して本プロパティの実体が保持する。</remarks>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThumbnailPresenter Presentation => _presenter;

    /// <summary>計算に必要な設定を取得または設定する。</summary>
    /// <value>設定。 既定は <see cref="ThumbnailOptions.Default"/>。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThumbnailOptions Options
    {
        get => _presenter.Options;
        set
        {
            _presenter.Options = value ?? ThumbnailOptions.Default;
            InvalidateLayout();
        }
    }

    /// <summary>外観を取得または設定する。</summary>
    /// <value>外観。 既定は <see cref="ThumbnailAppearance.Default"/>。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThumbnailAppearance Appearance
    {
        get => _presenter.Appearance;
        set
        {
            _presenter.Appearance = value ?? ThumbnailAppearance.Default;
            InvalidateLayout();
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
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<ThumbnailDrawPlan, ThumbnailDrawPlan>? DrawPlanResolver
    {
        get => _drawPlanResolver;
        set
        {
            _drawPlanResolver = value;
            Invalidate();
        }
    }

    /// <summary>描画計画を差し替える関数の保持先。<see cref="DrawPlanResolver"/> が変更時に反映する。</summary>
    private Func<ThumbnailDrawPlan, ThumbnailDrawPlan>? _drawPlanResolver;
    /// <summary>暗色テーマのときの地の色。</summary>
    private static readonly Color s_darkThemeBackground = Color.FromArgb(0xFF, 0x20, 0x20, 0x20);

    /// <summary>暗色テーマのときの文字の色（強調の帯の計算へ渡す）。</summary>
    private static readonly Color s_darkThemeText = Color.FromArgb(0xFF, 0xE8, 0xE8, 0xE8);

    /// <summary>暗色テーマのときのアクセント色（強調の帯の計算へ渡す）。</summary>
    private static readonly Color s_darkThemeAccent = Color.FromArgb(0xFF, 0x4C, 0x8B, 0xF5);

    /// <summary>暗色テーマかどうかを取得または設定する。</summary>
    /// <value>暗色テーマの場合は true。 既定は false。</value>
    /// <remarks>
    /// <b>見た目へ反映する</b>: 地の色と、強調の帯を解くための文字色・アクセント色を切り替える
    /// （記録と再描画だけでは明暗を切り替えても画素が変わらない。実測）。
    /// </remarks>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDarkTheme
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
            BackColor = value ? s_darkThemeBackground : SystemColors.Window;
            _log.LogSettingChanged(nameof(IsDarkTheme), previous, value);
            Invalidate();
        }
    }

    /// <summary>画像の幅（DIP）を取得または設定する。</summary>
    /// <value>表示モードの一辺。 0 以下の指定は既定の下限へ引き上げる。</value>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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
            _log.LogSettingChangedTrace(nameof(ImageWidth), previous.ToString(System.Globalization.CultureInfo.InvariantCulture), value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Refresh();
        }
    } = 96;

    /// <summary>項目数を取得する。</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int ItemCount => _items.Count;

    /// <summary>選択中の添字を取得または設定する。</summary>
    /// <value>項目の添字。 選択が無い場合は -1。</value>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selection.Index;
        set
        {
            _selection.Select(value, _items.Count);
            Invalidate();
        }
    }

    /// <summary>見えている項目の範囲を取得する。</summary>
    /// <value>ビューポートと交差する項目の範囲。 項目が無い場合は空。</value>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThumbnailRange VisibleRange
        => EnsureLayout().VisibleRange(-AutoScrollPosition.Y, ClientSize.Height);


    /// <summary>項目の外枠の矩形（内容の座標）を取得する。</summary>
    /// <param name="index">項目の添字。</param>
    /// <returns>外枠の矩形。 範囲外の場合は空の矩形。</returns>
    public EsRect SlotBounds(int index)
        => index >= 0 && index < _items.Count ? EnsureLayout().GetSlot(index) : default;

    /// <summary>一覧を空にする。</summary>
    public void ClearItems()
    {
        var previous = _items.Count;
        foreach (var item in _items)
        {
            item.Image?.Dispose();
        }

        _items.Clear();
        _hoveredIndex = -1;
        _selection.Clear();
        InvalidateLayout();
        _log.LogItemCountChanged(previous, 0);
    }

    /// <summary>サムネイルを 1 件追加する。</summary>
    /// <param name="image">表示する画像。 所有権は移動しない（本コントロールは表示用の複製を持つ）。</param>
    /// <param name="caption">サムネイルの下へ表示する名前。</param>
    /// <param name="toolTip">ツールヒント。 null または空の場合は表示しない。</param>
    /// <param name="tag">2 回押しの通知へ渡す任意の値。</param>
    /// <returns>追加した項目の添字。</returns>
    public int Add(EsReadOnlyBitmap? image, string caption, string? toolTip = null, object? tag = null)
    {
        var item = new Item(image, caption, toolTip, tag);
        item.UpdateHeight(ImageWidth);
        var previous = _items.Count;
        _items.Add(item);
        InvalidateLayout();
        _log.LogItemCountChanged(previous, _items.Count);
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
        var previous = item.Source;
        item.SetImage(image);
        item.UpdateHeight(ImageWidth);
        InvalidateLayout();
        _log.LogImageChanged($"Image[{index}]", previous, image);
    }

    /// <summary>項目の名前を差し替える。</summary>
    /// <param name="index">項目の添字。</param>
    /// <param name="caption">新しい名前。</param>
    public void SetCaption(int index, string caption)
    {
        if (index >= 0 && index < _items.Count)
        {
            var previous = _items[index].Caption;
            _items[index].SetCaption(caption);
            Invalidate();
            _log.LogSettingChangedTrace(
                $"Caption[{index}]", LogText.ToPreview(previous), LogText.ToPreview(caption));
        }
    }

    /// <summary>項目を表示領域へスクロールする。</summary>
    /// <param name="index">項目の添字。</param>
    public void ScrollToIndex(int index)
    {
        var layout = EnsureLayout();
        if (index < 0 || index >= layout.Count)
        {
            return;
        }

        var slot = layout.GetSlot(index);
        var top = -AutoScrollPosition.Y;
        if (slot.Y < top)
        {
            AutoScrollPosition = new Point(0, (int)slot.Y);
        }
        else if (slot.Bottom > top + ClientSize.Height)
        {
            AutoScrollPosition = new Point(0, (int)Math.Max(0, slot.Bottom - ClientSize.Height));
        }
    }

    /// <summary>配置を解決し直す。</summary>
    /// <summary>配置と見た目を解決し直す（基底の <see cref="Control.Refresh"/> は再描画だけのため、配置の解決も行う本メソッドで隠す）。</summary>
    public new void Refresh() => InvalidateLayout();

    /// <summary>項目を描画する。</summary>
    /// <param name="e">描画のイベント引数。</param>
    /// <remarks>
    /// <b>見えている項目だけを描く</b>: 全件を描くと、フォルダーのファイル数に比例して
    /// GDI+ のオブジェクト（<see cref="Font"/> / <see cref="SolidBrush"/>）を作ることになり、
    /// スクロールのたびにその費用がかかる。 範囲は
    /// <see cref="ThumbnailLayoutResult.VisibleRange"/> が持つ（判定を 2 か所に書かない）。
    /// </remarks>
    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        base.OnPaint(e);

        var layout = EnsureLayout();
        if (layout.Count == 0)
        {
            return;
        }

        // AutoScrollPosition はスクロール時に負の値になる（内容の座標 = クライアント座標 - スクロール位置）
        var range = layout.VisibleRange(-AutoScrollPosition.Y, ClientSize.Height);
        if (range.IsEmpty)
        {
            return;
        }

        var state = e.Graphics.Save();
        try
        {
            e.Graphics.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);
            for (var i = range.First; i <= range.Last && i < _items.Count; i++)
            {
                DrawTile(e.Graphics, layout, i);
            }
        }
        finally
        {
            e.Graphics.Restore(state);
        }
    }

    /// <summary>1 件分の項目を描画する。</summary>
    /// <param name="graphics">描画先。</param>
    /// <param name="layout">配置。</param>
    /// <param name="index">項目の添字。</param>
    private void DrawTile(Graphics graphics, ThumbnailLayoutResult layout, int index)
    {
        var item = _items[index];
        var plan = _presenter.ResolveDrawPlan(
            layout, index, item.Caption, _selection.Index, _hoveredIndex, MeasureText);
        plan = DrawPlanResolver?.Invoke(plan) ?? plan;

        foreach (var layer in plan.Layers)
        {
            switch (layer)
            {
                case ThumbnailDrawLayer.Background:
                    // 帯の色は UI のテーマが決める（テーマを持たない WinForms はシステムの色を使う）
                    graphics.FillRectangle(GetBrush(ResolveHighlightArgb(plan)), ToRect(plan.Slot));
                    break;

                case ThumbnailDrawLayer.Shadow:
                    DrawShadow(graphics, plan);
                    break;

                case ThumbnailDrawLayer.Image:
                    if (item.Image is { } image)
                    {
                        var previous = graphics.InterpolationMode;
                        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                        graphics.PixelOffsetMode = PixelOffsetMode.Half;
                        graphics.SmoothingMode = SmoothingMode.None;
                        try
                        {
                            graphics.DrawImage(image, ToRect(plan.Image));
                        }
                        finally
                        {
                            graphics.InterpolationMode = previous;
                        }
                    }

                    break;

                case ThumbnailDrawLayer.Label:
                    DrawLabel(graphics, plan);
                    break;
            }
        }
    }

    /// <summary>影を描画する（1 画素の帯を単色で塗る）。</summary>
    /// <param name="graphics">描画先。</param>
    /// <param name="plan">描画計画。</param>
    private void DrawShadow(Graphics graphics, ThumbnailDrawPlan plan)
    {
        if (plan.Shadow is not { } shadow)
        {
            return;
        }

        // アイテムの描画は DIP と同じ単位（倍率 1）で行う
        foreach (var band in shadow.BuildDeviceBands(
            plan.Image.X, plan.Image.Y, plan.Image.Width, plan.Image.Height, scaling: 1))
        {
            graphics.FillRectangle(GetBrush(band.Argb), band.X, band.Y, band.Width, band.Height);
        }
    }

    /// <summary>名前を描画する。</summary>
    /// <param name="graphics">描画先。</param>
    /// <param name="plan">描画計画。</param>
    /// <remarks>
    /// <b>文字サイズは DIP から pt へ換算する</b>: 描画計画の文字サイズは DIP（96 DPI 基準）だが、<br/>
    /// <see cref="Font"/> のコンストラクターは pt を受け取る。 DIP の値をそのまま渡すと 1.33 倍の大きさになり、<br/>
    /// 他の UI 版（11 DIP）より文字が大きくなる。<br/>
    /// <b>文言は計画の値を使う</b>: 省略（拡張子を残す）は提示層が決めるため、ここで独自に省略しない<br/>
    /// （<see cref="TextFormatFlags.EndEllipsis"/> を併用すると、計画の省略記号のさらに後ろが省略される）。<br/>
    /// <b>上下の余白は矩形を内側へ縮めて表す</b>: 余白は名前行の内側の余白であるため、文字を置く矩形から除く。
    /// </remarks>
    private void DrawLabel(Graphics graphics, ThumbnailDrawPlan plan)
    {
        var font = GetFont(plan.Label.FontSize, plan.Label.IsBold);
        var color = plan.Label.ForegroundArgb == 0 ? ForeColor : ToColor(plan.Label.ForegroundArgb);
        var bounds = plan.Label.Bounds;
        var padding = (int)Math.Ceiling(plan.Label.VerticalPadding);
        var rect = ToRect(new EsRect(
            bounds.X,
            bounds.Y + padding,
            bounds.Width,
            Math.Max(0, bounds.Height - (padding * 2))));

        TextRenderer.DrawText(
            graphics,
            plan.Label.Text,
            font,
            rect,
            color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
    }

    /// <summary>強調の帯の色を解決する。</summary>
    /// <param name="plan">描画計画。</param>
    /// <returns>帯の色（<c>0xAARRGGBB</c>。 0 は描かない）。</returns>
    /// <remarks>
    /// WinForms はテーマを持たないため、文字色はコントロールの <see cref="Control.ForeColor"/>、<br/>
    /// アクセント色はシステムの選択色（<see cref="SystemColors.Highlight"/>）を使う。<br/>
    /// 暗色テーマ（<see cref="IsDarkTheme"/>）のときは、地の色に合わせた文字色とアクセント色を使う。
    /// </remarks>
    private uint ResolveHighlightArgb(ThumbnailDrawPlan plan)
    {
        var text = ToArgb(IsDarkTheme ? s_darkThemeText : ForeColor);
        var accent = ToArgb(IsDarkTheme ? s_darkThemeAccent : SystemColors.Highlight);
        return _presenter.Appearance.ResolveHighlightArgb(plan.Highlight, text, accent);
    }

    /// <summary>色を <c>0xAARRGGBB</c> にする。</summary>
    /// <param name="color">色。</param>
    /// <returns>色（<c>0xAARRGGBB</c>）。</returns>
    private static uint ToArgb(Color color) => ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;

    /// <summary>折り返した名前の実寸を測る。</summary>
    /// <param name="text">測る文言。</param>
    /// <param name="maxWidth">折り返す幅（DIP）。</param>
    /// <param name="fontSize">文字サイズ（DIP）。</param>
    /// <param name="isBold">太字で描くかどうか。</param>
    /// <returns>折り返した後の実寸（DIP）。</returns>
    /// <remarks>
    /// <b>描画と同じ API で測る</b>: 名前は <see cref="TextRenderer"/> で描くため、同じ <see cref="TextFormatFlags.WordBreak"/> で測る<br/>
    /// （測る API と描く API が違うと行数が一致せず、省略した名前がさらに折り返されて切れる）。
    /// </remarks>
    private EsSize MeasureText(string text, double maxWidth, double fontSize, bool isBold)
    {
        var font = GetFont(fontSize, isBold);
        var size = TextRenderer.MeasureText(
            text,
            font,
            new Size(Math.Max(1, (int)Math.Ceiling(maxWidth)), int.MaxValue),
            TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);

        return new EsSize(size.Width, size.Height);
    }

    /// <summary>指定した大きさ・太さのフォントを取得する（同じものは使い回す）。</summary>
    /// <param name="fontSize">文字サイズ（DIP。 96 DPI 基準）。</param>
    /// <param name="bold">太字にするか。</param>
    /// <returns>フォント。 破棄は本コントロールが行う（呼び出し側で破棄しない）。</returns>
    private Font GetFont(double fontSize, bool bold)
    {
        // DIP → pt の換算は DpiScaler が単一所有する。 キーは 1/100 pt の整数（同じ値なら同じフォント）
        var points = DpiScaler.ToPoint(fontSize);
        var key = ((int)Math.Round(points * 100), bold);
        if (!_fonts.TryGetValue(key, out var font))
        {
            font = new Font(
                DefaultFont.FontFamily,
                (float)points,
                bold ? FontStyle.Bold : FontStyle.Regular,
                GraphicsUnit.Point);
            _fonts[key] = font;
        }

        return font;
    }

    /// <summary>指定した色のブラシを取得する（同じ色は使い回す）。</summary>
    /// <param name="argb">色（<c>0xAARRGGBB</c>）。</param>
    /// <returns>ブラシ。 破棄は本コントロールが行う（呼び出し側で破棄しない）。</returns>
    private SolidBrush GetBrush(uint argb)
    {
        if (!_brushes.TryGetValue(argb, out var brush))
        {
            brush = new SolidBrush(ToColor(argb));
            _brushes[argb] = brush;
        }

        return brush;
    }

    /// <summary>ポインターの移動に合わせてホバーを切り替える。</summary>
    /// <param name="e">マウスのイベント引数。</param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        var index = EnsureLayout().IndexAt(new EsPoint(e.X - AutoScrollPosition.X, e.Y - AutoScrollPosition.Y));
        if (index == _hoveredIndex)
        {
            return;
        }

        _hoveredIndex = index;
        _toolTip.SetToolTip(this, index >= 0 && index < _items.Count ? _items[index].ToolTip : null);
        Invalidate();
    }

    /// <summary>ポインターが外れたときにホバーを解除する。</summary>
    /// <param name="e">イベントの引数。</param>
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoveredIndex < 0)
        {
            return;
        }

        _hoveredIndex = -1;
        Invalidate();
    }

    /// <summary>項目が押されたときに選択を移す。</summary>
    /// <param name="e">マウスのイベント引数。</param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _selection.Select(
            EnsureLayout().IndexAt(new EsPoint(e.X - AutoScrollPosition.X, e.Y - AutoScrollPosition.Y)),
            _items.Count);
    }

    /// <summary>項目が 2 回押されたときに通知する。</summary>
    /// <param name="e">マウスのイベント引数。</param>
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var index = EnsureLayout().IndexAt(new EsPoint(e.X - AutoScrollPosition.X, e.Y - AutoScrollPosition.Y));
        if (index < 0 || index >= _items.Count)
        {
            return;
        }

        _selection.Select(index, _items.Count);
        _log.LogItemActivated(index, _items[index].Tag);
        ItemActivated?.Invoke(this, new ThumbnailActivatedEventArgs(index, _items[index].Tag));
    }

    /// <summary>大きさが変わったときに配置を解決し直す。</summary>
    /// <param name="e">イベントの引数。</param>
    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        InvalidateLayout();
    }

    /// <summary>保持している資源を解放する。</summary>
    /// <param name="disposing">マネージドの資源も解放する場合は true。</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var item in _items)
            {
                item.Image?.Dispose();
            }

            _items.Clear();

            // 描画のキャッシュ（GDI+ のオブジェクト）も解放する
            foreach (var font in _fonts.Values)
            {
                font.Dispose();
            }

            _fonts.Clear();
            foreach (var brush in _brushes.Values)
            {
                brush.Dispose();
            }

            _brushes.Clear();
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>配置を解決し直す。</summary>
    private void InvalidateLayout()
    {
        _layout = null;
        var layout = EnsureLayout();
        AutoScrollMinSize = new Size((int)Math.Ceiling(layout.ContentSize.Width), (int)Math.Ceiling(layout.ContentSize.Height));
        Invalidate();
    }

    /// <summary>配置を取得する（未解決の場合は解決する）。</summary>
    /// <returns>配置。</returns>
    private ThumbnailLayoutResult EnsureLayout()
    {
        if (_layout is { } cached)
        {
            return cached;
        }

        var heights = new double[_items.Count];
        for (var i = 0; i < _items.Count; i++)
        {
            heights[i] = _items[i].ImageHeight;
        }

        var layout = _presenter.ResolveLayout(Math.Max(0, ClientSize.Width), ImageWidth, heights);
        _layout = layout;
        return layout;
    }

    /// <summary>色（<c>0xAARRGGBB</c>）を GDI+ の色へ変換する。</summary>
    /// <param name="argb">色（<c>0xAARRGGBB</c>）。</param>
    /// <returns>GDI+ の色。</returns>
    private static Color ToColor(uint argb)
        => Color.FromArgb((int)(argb >> 24), (int)((argb >> 16) & 0xFF), (int)((argb >> 8) & 0xFF), (int)(argb & 0xFF));

    /// <summary>矩形を GDI+ の矩形へ変換する。</summary>
    /// <param name="rect">矩形（DIP）。</param>
    /// <returns>GDI+ の矩形（端数は四捨五入する）。</returns>
    private static Rectangle ToRect(EsRect rect)
        => new(
            (int)Math.Round(rect.X),
            (int)Math.Round(rect.Y),
            Math.Max(0, (int)Math.Round(rect.Width)),
            Math.Max(0, (int)Math.Round(rect.Height)));

    /// <summary>一覧に並べる 1 件（画像・名前・状態）。</summary>
    private sealed class Item(EsReadOnlyBitmap? image, string caption, string? toolTip, object? tag)
    {
        /// <summary>受け取った画像（真実。 所有しない）。</summary>
        public EsReadOnlyBitmap? Source { get; private set; } = image;

        /// <summary>表示用の画像（本項目が所有する。 GDI+ で描くためにコアの画像から作る）。</summary>
        public Bitmap? Image { get; private set; } = ToDrawingBitmap(image);

        /// <summary>表示する名前。</summary>
        public string Caption { get; set; } = caption;

        /// <summary>利用者が渡したツールヒントの本文（null または空は名前だけを出す）。</summary>
        private readonly string? _toolTipText = toolTip;

        /// <summary>ツールヒント（省略していない名前 + ホストの付加情報）。</summary>
        public string ToolTip { get; private set; } =
            string.IsNullOrEmpty(toolTip) ? caption : $"{caption}{Environment.NewLine}{toolTip}";

        /// <summary>名前を差し替える（ツールヒントも追随させる）。</summary>
        /// <param name="caption">新しい名前。</param>
        public void SetCaption(string caption)
        {
            Caption = caption;
            ToolTip = string.IsNullOrEmpty(_toolTipText) ? caption : $"{caption}{Environment.NewLine}{_toolTipText}";
        }

        /// <summary>2 回押しの通知へ渡す任意の値。</summary>
        public object? Tag { get; } = tag;

        /// <summary>画像の表示高さ（DIP）。</summary>
        public double ImageHeight { get; private set; }

        /// <summary>表示する画像を差し替える（直前の表示用の画像は解放する）。</summary>
        /// <param name="value">新しい画像。 null の場合は画像を消す。</param>
        public void SetImage(EsReadOnlyBitmap? value)
        {
            Image?.Dispose();
            Source = value;
            Image = ToDrawingBitmap(value);
        }

        /// <summary>画像の縦横比から表示高さを求め直す。</summary>
        /// <param name="imageWidth">画像の幅（DIP）。</param>
        public void UpdateHeight(double imageWidth)
            => ImageHeight = Source is null
                ? imageWidth
                : ThumbnailPresenter.ResolveImageHeight(imageWidth, Source.Width, Source.Height);

        /// <summary>コアの画像を GDI+ の画像へ変換する（変換は Interop が単一所有する）。</summary>
        /// <param name="source">コアの画像。 null は画像なし。</param>
        /// <returns>GDI+ の画像。 null は画像なし。</returns>
        private static Bitmap? ToDrawingBitmap(EsReadOnlyBitmap? source)
            => source is null ? null : EsBitmapDrawingInterop.ToDrawingBitmap(source);
    }
}