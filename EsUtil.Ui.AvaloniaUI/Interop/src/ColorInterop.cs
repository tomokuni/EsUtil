using Avalonia.Media;
using DrawingColor = System.Drawing.Color;

using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Ui.AvaloniaUI.Interop;

/// <summary>Avalonia の色型とコア色型（<see cref="DrawingColor"/>）を相互変換する。</summary>
/// <remarks>
/// コアロジックの色は <see cref="DrawingColor"/>（`System.Drawing.Primitives`。 クロスプラットフォーム）で扱い、<br/>
/// UI 境界でのみ本クラスで変換する。<br/>
/// 変換は拡張メソッドとして提供し、呼び出し側は `using EsUtil.Ui.AvaloniaUI.Interop;` のみで利用できる。<br/>
/// <see cref="DrawingColor"/> は `System.Drawing.Common`（Windows 専用の描画 API）ではなく<br/>
/// 共有フレームワーク同梱の値型（`System.Drawing.Primitives`）である。
/// </remarks>
public static class ColorInterop
{
    /// <summary>コア色型を Avalonia の色型へ変換する。</summary>
    /// <param name="color">変換元の色。</param>
    /// <returns>Avalonia の色（ARGB はそのまま保持される）。</returns>
    public static Color ToAvaloniaColor(this DrawingColor color) => new(color.A, color.R, color.G, color.B);

    /// <summary>Avalonia の色型をコア色型へ変換する。</summary>
    /// <param name="color">変換元の色。</param>
    /// <returns>コアの色（ARGB はそのまま保持される）。</returns>
    public static DrawingColor ToDrawingColor(this Color color) => DrawingColor.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>Avalonia の色型を `0xAARRGGBB` の 32 ビット値へ変換する。</summary>
    /// <param name="color">変換元の色。</param>
    /// <returns>`0xAARRGGBB` 形式の値（UI の描画 API が受け取る形式）。</returns>
    public static uint ToPackedArgb(this Color color) => color.ToDrawingColor().ToPackedArgb();
}