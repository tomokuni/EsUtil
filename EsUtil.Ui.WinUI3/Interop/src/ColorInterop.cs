using WinUIColor = Windows.UI.Color;
using DrawingColor = System.Drawing.Color;

using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Ui.WinUI3.Interop;

/// <summary>コア色型（<see cref="System.Drawing.Color"/>）と WinUI 3 の色型を相互変換する。</summary>
/// <remarks>
/// 変換は拡張メソッドとして提供し、呼び出し側は `using EsUtil.Ui.WinUI3.Interop;` のみで利用できる。<br/>
/// ARGB はそのまま保持する（色の意味は変えない）。
/// </remarks>
public static class ColorInterop
{
    /// <summary>コア色型を WinUI 3 の色型へ変換する。</summary>
    /// <param name="color">変換元の色。</param>
    /// <returns>WinUI 3 の色（ARGB はそのまま保持される）。</returns>
    public static WinUIColor ToWinUIColor(this DrawingColor color)
        => WinUIColor.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>WinUI 3 の色型をコア色型へ変換する。</summary>
    /// <param name="color">変換元の色。</param>
    /// <returns>コアの色（ARGB はそのまま保持される）。</returns>
    public static DrawingColor ToDrawingColor(this WinUIColor color)
        => DrawingColor.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>WinUI 3 の色型を `0xAARRGGBB` の 32 ビット値へ変換する。</summary>
    /// <param name="color">変換元の色。</param>
    /// <returns>`0xAARRGGBB` 形式の値（UI の描画 API が受け取る形式）。</returns>
    public static uint ToPackedArgb(this WinUIColor color) => color.ToDrawingColor().ToPackedArgb();
}