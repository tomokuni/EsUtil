using MewUIColor = Aprillz.MewUI.Color;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.MewUI.Interop;

/// <summary>コア色型（<see cref="System.Drawing.Color"/>）と MewUI の色型を相互変換する。</summary>
/// <remarks>
/// 変換は拡張メソッドとして提供し、呼び出し側は <c>using EsUtil.Ui.MewUI.Interop;</c> のみで利用できる。<br/>
/// ARGB はそのまま保持する（色の意味は変えない）。
/// </remarks>
public static class ColorInterop
{
    /// <summary>コア色型を MewUI の色型へ変換する。</summary>
    /// <param name="color">変換元の色。</param>
    /// <returns>MewUI の色（ARGB はそのまま保持される）。</returns>
    public static MewUIColor ToMewUIColor(this DrawingColor color)
        => MewUIColor.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>MewUI の色型をコア色型へ変換する。</summary>
    /// <param name="color">変換元の色。</param>
    /// <returns>コアの色（ARGB はそのまま保持される）。</returns>
    public static DrawingColor ToDrawingColor(this MewUIColor color)
        => DrawingColor.FromArgb(color.A, color.R, color.G, color.B);
}
