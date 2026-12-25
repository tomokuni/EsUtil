using Avalonia.Media;
using EsUtil.Platform.Core.Caching;
using EsUtil.Platform.Core.Imaging;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Ui.AvaloniaUI.Interop.Imaging;

/// <summary>コア色型に対応するブラシを容量制限付きで共有するキャッシュ（Flyweight）。</summary>
/// <remarks>
/// <b>位置付け</b>: 描画とラベル要素の配置はどちらも「色 → ブラシ」の変換を必要とするため、<br/>
/// 変換と容量管理（無制限のメモリ増加の防止）の所有者を本クラスへ集約する<br/>
/// （描画アダプタとラベル要素の配置が別々にキャッシュを持つと、同じ色が二重に保持され容量も二重になる）。<br/>
/// <br/>
/// <b>変換</b>: 色の型変換は <see cref="ColorInterop"/> が単一所有する（本クラスは呼ぶだけ）。<br/>
/// ブラシは不変であり、同じ色で使い回しても描画結果は変わらない。<br/>
/// <br/>
/// <b>容量</b>: 容量に達すると最も長く使われていない値を 1 件だけ退避する（<see cref="CapacityLimitedCache{TKey, TValue}"/> が単一所有する）。
/// </remarks>
public static class SolidColorBrushCache
{
    /// <summary>色に対応するブラシのキャッシュ（容量制限付き）。</summary>
    private static readonly CapacityLimitedCache<Color, SolidColorBrush> s_brushes =
        new(static color => new SolidColorBrush(color));

    /// <summary>色に対応するブラシを取得する（同じ色は共有する）。</summary>
    /// <param name="color">ブラシへ変換する色。</param>
    /// <returns>色に対応するブラシ。</returns>
    public static SolidColorBrush GetOrCreate(DrawingColor color)
        => s_brushes.GetOrAdd(color.ToAvaloniaColor());

    /// <summary>パックした ARGB（<c>0xAARRGGBB</c>）に対応するブラシを取得する（同じ色は共有する）。</summary>
    /// <param name="argb">ブラシへ変換する色（<c>0xAARRGGBB</c>）。</param>
    /// <returns>色に対応するブラシ。</returns>
    public static SolidColorBrush GetOrCreate(uint argb)
        => s_brushes.GetOrAdd(DrawingColorExtensions.FromPackedArgb(argb).ToAvaloniaColor());
}
