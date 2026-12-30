using System.Drawing.Imaging;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.ZoomView.WinForms.Tests;

/// <summary>テスト用の描画先（GDI+ の描画面と画素読み取り）。</summary>
/// <remarks>
/// ウィンドウを必要としないため UI 初期化なしで検証できる。<br/>
/// 初期状態は透明（コントロールの下地を塗らない前提と同じ）。<br/>
/// 内部は乗算済みアルファで保持されるが、<c>Bitmap.GetPixel</c> は非乗算の色を返す。
/// </remarks>
internal sealed class RenderTarget : IDisposable
{
    /// <summary>実際の画素を保持するビットマップ。</summary>
    private readonly Bitmap _bitmap;

    /// <summary>描画に使用する描画面。</summary>
    private readonly Graphics _graphics;

    /// <summary>指定サイズの描画先を初期化する（透明で初期化する）。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    public RenderTarget(int width, int height)
    {
        _bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
        _graphics = Graphics.FromImage(_bitmap);
        _graphics.Clear(DrawingColor.Transparent);
    }

    /// <summary>描画に使用する描画面。</summary>
    public Graphics Graphics => _graphics;

    /// <summary>描画先のサイズ。</summary>
    public Size Size => new(_bitmap.Width, _bitmap.Height);

    /// <summary>指定座標の画素色を取得する。</summary>
    /// <param name="x">X 座標。</param>
    /// <param name="y">Y 座標。</param>
    /// <returns>画素色（非乗算）。</returns>
    public DrawingColor GetPixel(int x, int y) => _bitmap.GetPixel(x, y);

    /// <summary>内部の資源を破棄する。</summary>
    public void Dispose()
    {
        _graphics.Dispose();
        _bitmap.Dispose();
    }
}