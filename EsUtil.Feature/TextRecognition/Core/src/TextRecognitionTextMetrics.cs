using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>重ねて描く 1 行の実寸と、文字の境界の位置（表示座標・DIP）を表す。</summary>
/// <remarks>
/// <b>境界の位置は文字数 + 1 個</b>である（先頭は 0）。 選択の矩形と「押した位置がどの文字の間か」の判定は
/// この位置だけを使う（文字の位置を UI とコアで二重に持たない）。<br/>
/// <b>実寸を測れない場合は文字数で按分する</b>（<see cref="Estimate"/>。 重ねた文字と選択の範囲が大きくずれない）。
/// </remarks>
/// <param name="Size">文字列の実寸（幅・高さ）。</param>
/// <param name="Offsets">文字の境界の位置（文字数 + 1 個。 先頭は 0、末尾は実寸の幅）。</param>
public sealed record TextRecognitionTextMetrics(EsSize Size, ImmutableArray<double> Offsets)
{
    /// <summary>文字の無い行の実寸を取得する。</summary>
    public static TextRecognitionTextMetrics Empty { get; } = new(EsSize.Zero, []);

    /// <summary>文字数を境界の数とみなして按分した実寸を作る。</summary>
    /// <param name="length">文字数。</param>
    /// <param name="size">文字列の実寸。</param>
    /// <returns>文字の境界を等間隔に置いた実寸（幅が 0 以下の場合は <see cref="Empty"/>）。</returns>
    /// <remarks>
    /// <b>測る仕組みが無いときだけ使う</b>（実際の字幅は文字ごとに違うため、比例配分は近似にしかならない）。
    /// </remarks>
    public static TextRecognitionTextMetrics Estimate(int length, EsSize size)
    {
        if (length <= 0 || !(size.Width > 0))
        {
            return Empty;
        }

        var offsets = ImmutableArray.CreateBuilder<double>(length + 1);
        for (var i = 0; i <= length; i++)
        {
            offsets.Add(size.Width * i / length);
        }

        return new TextRecognitionTextMetrics(size, offsets.ToImmutable());
    }

    /// <summary>文字の境界の位置を取得する。</summary>
    /// <param name="index">文字の添字（0 以上、文字数以下）。</param>
    /// <returns>境界の位置。 範囲外の場合は先頭または末尾へ寄せた位置。</returns>
    /// <remarks><b>測った位置が文字数と合わない場合も安全に扱う</b>（境界を返すのは 0 〜 文字数）。</remarks>
    public double ResolveOffset(int index)
    {
        if (Offsets.IsDefaultOrEmpty)
        {
            return 0;
        }

        var last = Offsets.Length - 1;
        return index <= 0 ? Offsets[0] : Offsets[Math.Min(index, last)];
    }

    /// <summary>文字数を取得する。</summary>
    /// <value>境界の数 - 1（境界が無い場合は 0）。</value>
    public int Length => Offsets.IsDefaultOrEmpty ? 0 : Offsets.Length - 1;
}
