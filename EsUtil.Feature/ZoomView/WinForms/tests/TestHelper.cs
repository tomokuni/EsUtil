using EsUtil.Platform.Core.Imaging;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Feature.ZoomView.WinForms.Tests;

/// <summary>テストで共用するユーティリティ。</summary>
internal static class TestHelper
{
    /// <summary>GDI+ のビットマップで「未描画」を表す画素色（透明。 成分はすべて 0）。</summary>
    /// <remarks>
    /// <see cref="DrawingColor.Transparent"/> は <c>ARGB(0, 255, 255, 255)</c> であり、<br/>
    /// 透明で消した画素（<c>ARGB(0, 0, 0, 0)</c>）と一致しないため、比較用の値を本クラスが単一所有する。
    /// </remarks>
    public static DrawingColor EmptyPixel => DrawingColor.FromArgb(0, 0, 0, 0);

    /// <summary>指定サイズの単色画像（読み取りの面）を生成する。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <param name="color">塗りつぶす色。</param>
    /// <returns>生成した画像（読み取りの面）。 破棄は呼び出し側。</returns>
    /// <remarks>テスト画像は生成後に書き換えないため、凍結して 0 コピーで読み取り専用の面へ渡す。</remarks>
    public static EsReadOnlyBitmap CreateBitmap(int width, int height, DrawingColor color)
    {
        using var created = EsBitmap.Create(width, height, color);
        created.SetReadOnly();
        return EsReadOnlyBitmap.FromBitmap(created);
    }

    /// <summary>描画先（描画面とその画素を読む手段）を生成する。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <returns>生成した描画先。 破棄は呼び出し側。</returns>
    public static RenderTarget CreateTarget(int width, int height) => new(width, height);
}