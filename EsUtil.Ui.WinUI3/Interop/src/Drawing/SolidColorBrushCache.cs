using EsUtil.Platform.Core.Caching;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace EsUtil.Ui.WinUI3.Interop.Drawing;

/// <summary>ARGB ごとに <see cref="SolidColorBrush"/> を使い回す容量制限付きのキャッシュ（Flyweight）。</summary>
/// <remarks>
/// <b>なぜ必要か</b>: 図形の層は毎フレーム数十個の矩形へ色を設定する。 反映のたびに
/// <c>new SolidColorBrush(...)</c> で作ると WinRT オブジェクトの割り当てと解放がフレーム数だけ積み上がり、
/// ドラッグ中の描画が目に見えて重くなる。<br/>
/// 色は有限（枠・ハンドル・暗転・十字線・ラベル）なので、ARGB をキーに 1 つだけ保持すれば足りる。<br/>
/// <br/>
/// <b>容量</b>: 容量に達すると最も長く使われていない値を 1 件だけ退避する（<see cref="CapacityLimitedCache{TKey, TValue}"/> が単一所有する）。<br/>
/// <b>UI スレッド専用</b>: <see cref="SolidColorBrush"/> は XAML のオブジェクトであり、UI スレッド以外から
/// 触れない。 本キャッシュも UI スレッドからのみ使う。
/// </remarks>
public static class SolidColorBrushCache
{
    /// <summary>ARGB ごとのブラシ（容量制限付き）。</summary>
    private static readonly CapacityLimitedCache<uint, SolidColorBrush> s_brushes =
        new(static argb => new SolidColorBrush(ToColor(argb)));

    /// <summary>指定の色のブラシを取得する（同じ色は同じインスタンス）。</summary>
    /// <param name="argb">色（<c>0xAARRGGBB</c>）。</param>
    /// <returns>ブラシ。</returns>
    public static SolidColorBrush GetOrCreate(uint argb) => s_brushes.GetOrAdd(argb);

    /// <summary>指定の色のブラシを取得する（同じ色は同じインスタンス）。</summary>
    /// <param name="color">色（不透明度はアルファ）。</param>
    /// <returns>ブラシ。</returns>
    public static SolidColorBrush GetOrCreate(System.Drawing.Color color)
        => GetOrCreate(((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B);

    /// <summary><c>0xAARRGGBB</c> を WinUI の色へ変換する。</summary>
    /// <param name="argb">色（<c>0xAARRGGBB</c>）。</param>
    /// <returns>WinUI の色。</returns>
    private static Color ToColor(uint argb) => Color.FromArgb(
        (byte)((argb >> 24) & 0xFF), (byte)((argb >> 16) & 0xFF), (byte)((argb >> 8) & 0xFF), (byte)(argb & 0xFF));
}
