using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Xunit;
using DrawingColor = System.Drawing.Color;

namespace EsUtil.Platform.Core.Tests.Imaging;

/// <summary><see cref="EsImageMagnifierSampler"/> の画素テスト（UI 非依存・並列実行）。</summary>
/// <remarks>
/// ルーペの拡大画像は「切り出し領域を最近傍で面へ写す」規則だけを持つ。 本テストは
/// <b>実際の画素</b>を比較して、写す位置・倍率・外側の扱いを固定する（ウィンドウ不要）。
/// </remarks>
public class EsImageMagnifierSamplerTests
{
    /// <summary>拡大元の色（赤）。</summary>
    private static readonly DrawingColor s_red = DrawingColor.FromArgb(255, 255, 0, 0);

    /// <summary>面の一辺（画素）。</summary>
    private const int SurfaceSize = 8;

    /// <summary>切り出した 1 画素を面全体へ引き伸ばす。</summary>
    [Fact]
    internal void Sample_切り出した1画素を面全体へ引き伸ばす()
    {
        using var source = CreateBitmap(4, s_red);
        var destination = new byte[SurfaceSize * SurfaceSize * EsReadOnlyBitmap.BytesPerPixel];

        EsImageMagnifierSampler.Sample(
            source, new EsRectInt(1, 1, 1, 1), new EsRect(0, 0, SurfaceSize, SurfaceSize), SurfaceSize, destination);

        for (var i = 0; i < destination.Length; i += EsReadOnlyBitmap.BytesPerPixel)
        {
            Assert.Equal(0, destination[i]);       // B
            Assert.Equal(0, destination[i + 1]);   // G
            Assert.Equal(255, destination[i + 2]); // R
            Assert.Equal(255, destination[i + 3]); // A
        }
    }

    /// <summary>描画先の矩形の外は透明のまま（下地が見える）。</summary>
    [Fact]
    internal void Sample_描画先の外は透明のまま()
    {
        using var source = CreateBitmap(4, s_red);
        var destination = new byte[SurfaceSize * SurfaceSize * EsReadOnlyBitmap.BytesPerPixel];

        // 面の左上 4×4 にだけ描く
        EsImageMagnifierSampler.Sample(
            source, new EsRectInt(0, 0, 2, 2), new EsRect(0, 0, 4, 4), SurfaceSize, destination);

        Assert.Equal(255, destination[((SurfaceSize * 1) + 1) * 4 + 3]);   // 内側（不透明）
        Assert.Equal(0, destination[((SurfaceSize * 1) + 6) * 4 + 3]);     // 外側（透明）
        Assert.Equal(0, destination[((SurfaceSize * 6) + 1) * 4 + 3]);     // 外側（透明）
    }

    /// <summary>拡大元の外へ出る部分は書かない（端の外は下地が見える）。</summary>
    [Fact]
    internal void Sample_拡大元の外は書かない()
    {
        using var source = CreateBitmap(4, s_red);
        var destination = new byte[SurfaceSize * SurfaceSize * EsReadOnlyBitmap.BytesPerPixel];

        // 画像の右下 2×2 を面上の 4×4 へ写す（画像の外も含む）
        EsImageMagnifierSampler.Sample(
            source, new EsRectInt(2, 2, 4, 4), new EsRect(0, 0, 4, 4), SurfaceSize, destination);

        Assert.Equal(255, destination[3]);                                  // (0,0) は画像の内側
        Assert.Equal(0, destination[((SurfaceSize * 3) + 3) * 4 + 3]);      // (3,3) は画像の外（透明）
    }

    /// <summary>面の寸法と書き込み先の長さが一致しない場合は例外。</summary>
    [Fact]
    internal void Sample_長さが合わない場合は例外()
    {
        using var source = CreateBitmap(4, s_red);

        Assert.Throws<ArgumentException>(() => EsImageMagnifierSampler.Sample(
            source, new EsRectInt(0, 0, 4, 4), new EsRect(0, 0, SurfaceSize, SurfaceSize), SurfaceSize, new byte[4]));
    }

    /// <summary>破棄済みの画像は例外。</summary>
    [Fact]
    internal void Sample_破棄済みの画像は例外()
    {
        var source = CreateBitmap(4, s_red);
        source.Dispose();

        Assert.Throws<ObjectDisposedException>(() => EsImageMagnifierSampler.Sample(
            source,
            new EsRectInt(0, 0, 4, 4),
            new EsRect(0, 0, SurfaceSize, SurfaceSize),
            SurfaceSize,
            new byte[SurfaceSize * SurfaceSize * EsReadOnlyBitmap.BytesPerPixel]));
    }

    /// <summary>最近傍で写す（拡大しても色を混ぜない）。</summary>
    [Fact]
    internal void Sample_最近傍で写す()
    {
        // 2×1 の画像（左が赤・右が青）を作る
        using var created = EsBitmap.Create(2, 1, s_red);
        created.SetPixel(1, 0, 255, 0, 0, 255);
        created.SetReadOnly();
        using var source = EsReadOnlyBitmap.FromBitmap(created);

        var destination = new byte[SurfaceSize * SurfaceSize * EsReadOnlyBitmap.BytesPerPixel];

        // 2×1 を面の上半分へ引き伸ばす（1 画素 = 4 面画素）
        EsImageMagnifierSampler.Sample(
            source, new EsRectInt(0, 0, 2, 1), new EsRect(0, 0, SurfaceSize, 4), SurfaceSize, destination);

        Assert.Equal(255, destination[2]);                                   // 左端は赤
        Assert.Equal(255, destination[3]);                                   // 左端は赤
        Assert.Equal(255, destination[(6 * 4) + 0]);                         // 右端は青（B）
        Assert.Equal(0, destination[(6 * 4) + 2]);                           // 右端は青（R は 0）
    }

    /// <summary>等倍（倍率 1）のときも、拡大と同じ規則で画素が並ぶ。</summary>
    [Fact]
    internal void Sample_等倍では画素がそのまま並ぶ()
    {
        // 3×3 の画像（位置ごとに違う色）を作る。 行と列で別の成分を変え、
        // **行・列が入れ替わっても通らない**ようにする（G は x、R は y に比例させる）
        using var created = EsBitmap.Create(3, 3, s_red);
        for (var y = 0; y < 3; y++)
        {
            for (var x = 0; x < 3; x++)
            {
                created.SetPixel(x, y, 255, (byte)(x * 60), (byte)(y * 60), 0);
            }
        }

        created.SetReadOnly();
        using var source = EsReadOnlyBitmap.FromBitmap(created);

        var destination = new byte[SurfaceSize * SurfaceSize * EsReadOnlyBitmap.BytesPerPixel];
        EsImageMagnifierSampler.Sample(
            source, new EsRectInt(0, 0, 3, 3), new EsRect(0, 0, 3, 3), SurfaceSize, destination);

        // 行を一続きで写す経路でも、画素ごとの走査と同じ結果になる。
        // **画素ごとに 4 バイト（BGRA）すべてを比べる**（青だけでは行・列の入れ替わりを検出できない）
        for (var y = 0; y < 3; y++)
        {
            for (var x = 0; x < 3; x++)
            {
                var expected = source.ReadOnlyPixels.Slice(((y * 3) + x) * EsReadOnlyBitmap.BytesPerPixel, EsReadOnlyBitmap.BytesPerPixel);
                var actual = destination.AsSpan(((y * SurfaceSize) + x) * EsReadOnlyBitmap.BytesPerPixel, EsReadOnlyBitmap.BytesPerPixel);
                Assert.True(expected.SequenceEqual(actual), $"({x}, {y}) の画素が一致しません: {actual[0]},{actual[1]},{actual[2]},{actual[3]}");
            }
        }
    }

    /// <summary>等倍で切り出しが画像の外へ出ても、内側だけを写す。</summary>
    [Fact]
    internal void Sample_等倍で画像の外へ出ても内側だけを写す()
    {
        using var source = CreateBitmap(4, s_red);
        var destination = new byte[SurfaceSize * SurfaceSize * EsReadOnlyBitmap.BytesPerPixel];

        // 画像の外（-2, -2）から 4×4 を切り出す（画像の内側は 2×2 だけ）
        EsImageMagnifierSampler.Sample(
            source, new EsRectInt(-2, -2, 4, 4), new EsRect(0, 0, 4, 4), SurfaceSize, destination);

        Assert.Equal(0, destination[3]);                                    // (0,0) は画像の外（透明）
        Assert.Equal(255, destination[((SurfaceSize * 2) + 2) * 4 + 3]);    // (2,2) は画像の内側（不透明）
    }


    /// <summary>単色の正方形の画像を作る。</summary>
    /// <param name="size">一辺のサイズ（画素）。</param>
    /// <param name="color">塗り色。</param>
    /// <returns>生成した画像（読み取りの面）。 破棄は呼び出し側。</returns>
    private static EsReadOnlyBitmap CreateBitmap(int size, DrawingColor color)
    {
        using var created = EsBitmap.Create(size, size, color);
        created.SetReadOnly();
        return EsReadOnlyBitmap.FromBitmap(created);
    }
}
