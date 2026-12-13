using WinUIColor = Windows.UI.Color;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.WinUI3.Interop;

/// <summary>コア色型（<see cref="System.Drawing.Color"/>）と WinUI 3 の色型を相互変換する。</summary>
/// <remarks>
/// 変換は拡張メソッドとして提供し、呼び出し側は <c>using EsUtil.Ui.WinUI3.Interop;</c> のみで利用できる。<br/>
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
}
