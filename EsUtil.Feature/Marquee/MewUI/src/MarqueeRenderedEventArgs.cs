using Aprillz.MewUI.Rendering;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.MewUI.Imaging;

namespace EsUtil.Feature.Marquee.MewUI;

/// <summary>描画完了（コントロールが図形を描き終えたこと）を通知するイベント引数。</summary>
/// <remarks>
/// <b>ホスト固有の付加情報を描くための入口である</b>: サイズラベルとカーソル座標ラベルは<br/>
/// コントロールがテキスト要素として配置するが、操作ラベル・情報ラベルなどアプリ固有の情報は<br/>
/// 本コントロールの概念ではないため、ホストが本イベントで自前で描く。<br/>
/// <br/>
/// <b>描画順はコアが単一所有する</b>: <see cref="MarqueeDrawPlan.Layers"/> は図形の順序を持ち、<br/>
/// ラベル（テキスト要素）はコントロールの子要素として描かれた後（＝最上位）に本イベントが発火する。<br/>
/// すなわちホストが描いた内容はラベルより前面に置かれる。<br/>
/// <br/>
/// <b>キャンバスの有効期間</b>: <see cref="Context"/> は描画中のみ有効である。<br/>
/// <b>座標系</b>: <see cref="Context"/> は DIP 座標で描けるため、ホストはそのまま DIP で描ける。
/// </remarks>
/// <remarks>描画完了イベント引数を初期化する。</remarks>
/// <param name="context">描画先のコンテキスト（DIP 座標）。</param>
/// <param name="content">1 フレーム分の描画内容。</param>
public sealed class MarqueeRenderedEventArgs(IGraphicsContext context, MarqueeDrawPlan content) : EventArgs
{
    /// <summary>描画先のコンテキスト（描画中のみ有効）。</summary>
    /// <value>コントロールの描画面。 ホストはここへ付加情報を描く。</value>
    public IGraphicsContext Context { get; } = context;

    /// <summary>ホスト固有の文字をコントロールの面へ描く。</summary>
    /// <param name="x">左端（DIP。 コントロールの左上が原点）。</param>
    /// <param name="y">上端（DIP。 コントロールの左上が原点）。</param>
    /// <param name="text">描く文字列。 空の場合は何もしない。</param>
    /// <param name="fontSize">文字サイズ（DIP）。</param>
    /// <param name="argb">文字色（<c>0xAARRGGBB</c>）。</param>
    /// <remarks>
    /// <b>文字の描画手段をコントロールが提供する</b>: 生のコンテキストはレイアウトを自前で作る必要があり、<br/>
    /// ホスト（サンプル）に同じ手順を書かせない。 本メソッドはコントロールのラベルと同じエンジンで描く<br/>
    /// （文字の実寸と描画が同じエンジンになる）。
    /// </remarks>
    public void AddText(double x, double y, string text, double fontSize, uint argb)
        => MewText.Draw(Context, text, x, y, fontSize, DrawingColorExtensions.FromPackedArgb(argb));

    /// <summary>コントロールの面へ矩形を追加する。</summary>
    /// <param name="x">左端（DIP）。</param>
    /// <param name="y">上端（DIP）。</param>
    /// <param name="width">幅（DIP）。 0 以下の場合は追加しない。</param>
    /// <param name="height">高さ（DIP）。 0 以下の場合は追加しない。</param>
    /// <param name="argb">塗り色（<c>0xAARRGGBB</c>。 透過度はアルファ）。</param>
    public void AddRect(double x, double y, double width, double height, uint argb)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        MewFill.FillRect(
            Context,
            new EsUtil.Platform.Core.Geometry.EsRect(x, y, width, height),
            DrawingColorExtensions.FromPackedArgb(argb));
    }

    /// <summary>1 フレーム分の描画内容（装飾・ハンドル・始点マーカー・ラベル・層の順序）。</summary>
    /// <value>コントロールが実際に描画に使った値（描くものが無い項目は空・null）。</value>
    /// <remarks>
    /// ラベルの契約も含むため、ホストは注目矩形（<see cref="MarqueeDrawPlan.FocusDipRect"/>）を基準に付加情報を配置できる。<br/>
    /// 文字の有無は <see cref="MarqueeDrawPlan.HasText"/> で判定できる。
    /// </remarks>
    public MarqueeDrawPlan Content { get; } = content;
}
