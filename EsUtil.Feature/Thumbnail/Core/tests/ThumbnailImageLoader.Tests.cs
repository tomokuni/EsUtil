using System.Drawing;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core;
using Microsoft.Extensions.Logging;
using Xunit;
using EsUtil.Feature.Thumbnail.Core.Internal;

namespace EsUtil.Feature.Thumbnail.Tests;

/// <summary><see cref="ThumbnailImageLoader"/> の単体テスト（縮小デコード・キャッシュ・失敗時の扱い）。</summary>
/// <remarks>
/// 実ファイルへ書き出した画像を読み込み、寸法・アルファ・同一性（キャッシュ）を検証する。<br/>
/// 復号は Windows の WIC を使うため、本クラスは Windows 専用である（対象フレームワークが Windows）。
/// </remarks>
public class ThumbnailImageLoaderTests : IDisposable
{
    /// <summary>キャッシュの最大保持数（一覧が表示する件数を渡す想定。 テストでは十分に大きい値を使う）。</summary>
    private const int Capacity = 100;

    /// <summary>テストで作成したファイルのパス（終了時に削除する）。</summary>
    private readonly List<string> _files = [];

    /// <summary>テストで作成した一時ファイルを削除する。</summary>
    public void Dispose()
    {
        foreach (var path in _files)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (EsErrors.IsRecoverable(ex))
            {
                // 一時ファイルの削除失敗はテスト結果に影響しない
            }
        }

        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData(400, 200, 100, 100, 50)]
    [InlineData(200, 400, 100, 50, 100)]
    [InlineData(1000, 1000, 320, 320, 320)]
    internal void Load_長辺が指定サイズへ縮小される(
        int sourceWidth, int sourceHeight, int maxSize, int expectedWidth, int expectedHeight)
    {
        var path = WriteImage(sourceWidth, sourceHeight, Color.Red);

        var thumbnail = ThumbnailImageLoader.Load(path, maxSize, Capacity);

        Assert.NotNull(thumbnail);
        Assert.Equal(expectedWidth, thumbnail!.Width);
        Assert.Equal(expectedHeight, thumbnail.Height);
    }

    [Fact]
    internal void Load_指定サイズ以下の画像は拡大しない()
    {
        var path = WriteImage(40, 20, Color.Red);

        var thumbnail = ThumbnailImageLoader.Load(path, 320, Capacity);

        Assert.NotNull(thumbnail);
        Assert.Equal(40, thumbnail!.Width);
        Assert.Equal(20, thumbnail.Height);
    }

    [Fact]
    internal void Load_半透明PNGのアルファが保持される()
    {
        // 半透明（アルファ 128）の赤を 1x1 で書き出し、デコード後もアルファが残ることを確認する
        var path = CreateTempPath(".png");
        using (var source = EsBitmap.Create(1, 1))
        {
            source.SetPixel(0, 0, b: 0, g: 0, r: 255, a: 128);
            source.Save(path);
        }

        _files.Add(path);

        var thumbnail = ThumbnailImageLoader.Load(path, 32, Capacity);

        Assert.NotNull(thumbnail);
        var (_, _, _, alpha) = thumbnail!.GetPixel(0, 0);
        Assert.InRange(alpha, 120, 136);
    }

    [Fact]
    internal void Load_Jpegのサムネイルも読み込める()
    {
        var path = WriteImage(300, 150, Color.Green, ".jpg");

        var thumbnail = ThumbnailImageLoader.Load(path, 150, Capacity);

        Assert.NotNull(thumbnail);
        Assert.Equal(150, thumbnail!.Width);
        Assert.Equal(75, thumbnail.Height);
    }

    [Fact]
    internal void Load_同じ条件では同一のインスタンスを共有する()
    {
        var path = WriteImage(400, 200, Color.Red);

        var first = ThumbnailImageLoader.Load(path, 100, Capacity);
        var second = ThumbnailImageLoader.Load(path, 100, Capacity);

        Assert.NotNull(first);
        Assert.Same(first, second);
    }

    /// <summary>復号前はキャッシュに無く、復号後はキャッシュから取得できることを検証する。</summary>
    [Fact]
    internal void TryGetCached_復号前後で取得可否が変わる()
    {
        var path = WriteImage(400, 200, Color.Red);

        Assert.False(ThumbnailImageLoader.TryGetCached(path, 100, Capacity, out var before));
        Assert.Null(before);

        var loaded = ThumbnailImageLoader.Load(path, 100, Capacity);
        Assert.True(ThumbnailImageLoader.TryGetCached(path, 100, Capacity, out var after));
        Assert.Same(loaded, after);
    }

    [Fact]
    internal void TryGetCached_ファイル状態の取得に失敗したらWarningで記録する()
    {
        var logger = new RecordingLogger();

        var cached = ThumbnailImageLoader.TryGetCached("\0", 100, Capacity, out var bitmap, logger);

        Assert.False(cached);
        Assert.Null(bitmap);
        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Levels));
        Assert.Contains("サムネイルを読み込めませんでした", Assert.Single(logger.Messages), StringComparison.Ordinal);
        Assert.NotNull(Assert.Single(logger.Exceptions));
    }

    [Fact]
    internal void Load_サイズが異なれば別のインスタンスを返す()
    {
        var path = WriteImage(400, 200, Color.Red);

        var small = ThumbnailImageLoader.Load(path, 100, Capacity);
        var large = ThumbnailImageLoader.Load(path, 200, Capacity);

        Assert.NotNull(small);
        Assert.NotNull(large);
        Assert.NotSame(small, large);
        Assert.Equal(100, small!.Width);
        Assert.Equal(200, large!.Width);
    }

    [Fact]
    internal void Load_存在しないファイルはnullを返す()
        => Assert.Null(ThumbnailImageLoader.Load(CreateTempPath(".png"), 100, Capacity));

    [Fact]
    internal void Load_画像でないファイルはnullを返す()
    {
        var path = CreateTempPath(".txt");
        File.WriteAllText(path, "これは画像ではありません");
        _files.Add(path);

        Assert.Null(ThumbnailImageLoader.Load(path, 100, Capacity));
    }

    [Fact]
    internal void Load_読み込みに失敗したらWarningで記録する()
    {
        var path = CreateTempPath(".png");
        File.WriteAllBytes(path, [1, 2, 3, 4, 5, 6, 7, 8]);
        _files.Add(path);
        var logger = new RecordingLogger();

        var thumbnail = ThumbnailImageLoader.Load(path, 100, Capacity, logger);

        Assert.Null(thumbnail);
        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Levels));
        Assert.Contains("サムネイルを読み込めませんでした", Assert.Single(logger.Messages), StringComparison.Ordinal);
        Assert.NotNull(Assert.Single(logger.Exceptions));
    }

    [Fact]
    internal void Load_壊れた画像データはnullを返す()
    {
        var path = CreateTempPath(".png");
        File.WriteAllBytes(path, [1, 2, 3, 4, 5, 6, 7, 8]);
        _files.Add(path);

        Assert.Null(ThumbnailImageLoader.Load(path, 100, Capacity));
    }

    [Fact]
    internal void Load_サイズ0以下は1ピクセルとして扱う()
    {
        var path = WriteImage(400, 200, Color.Red);

        var thumbnail = ThumbnailImageLoader.Load(path, 0, Capacity);

        Assert.NotNull(thumbnail);
        Assert.Equal(1, thumbnail!.Width);
        Assert.Equal(1, thumbnail.Height);
    }

    [Fact]
    internal void Load_拡張子が大文字でも読み込める()
    {
        var path = WriteImage(80, 40, Color.Red, ".PNG");

        var thumbnail = ThumbnailImageLoader.Load(path, 40, Capacity);

        Assert.NotNull(thumbnail);
        Assert.Equal(40, thumbnail!.Width);
    }

    /// <summary>EXIF の向きがサムネイルにも適用されることを検証する。</summary>
    /// <remarks>
    /// <b>4 つの UI 版が同じ結果になることの根拠</b>: 縮小と EXIF の適用は本ローダー（コアの
    /// <c>EsReadOnlyBitmap.Load(string, int)</c>）が単一所有する。 向き 6（90 度回転）の JPEG は
    /// 幅と高さが入れ替わるため、寸法で適用の有無が分かる。
    /// </remarks>
    [Fact]
    internal void Load_EXIFの向きを適用する()
    {
        var path = CreateTempPath(".jpg");
        using (var source = EsBitmap.Create(64, 32, Color.Red))
        {
            source.Save(path);
        }

        File.WriteAllBytes(path, AddExifOrientation(File.ReadAllBytes(path), orientation: 6));
        _files.Add(path);

        var thumbnail = ThumbnailImageLoader.Load(path, 32, Capacity);

        Assert.NotNull(thumbnail);

        // 向き 6 は 90 度回転であり、長辺（64）が上限へ縮小されて縦長になる
        Assert.Equal(16, thumbnail!.Width);
        Assert.Equal(32, thumbnail.Height);
    }

    /// <summary>一時ファイルのパスを作る。</summary>
    /// <param name="extension">拡張子（先頭のドットを含む）。</param>
    /// <returns>一時フォルダー内の一意なパス。</returns>
    private static string CreateTempPath(string extension)
        => Path.Combine(Path.GetTempPath(), $"se_thumbnail_{Guid.NewGuid():N}{extension}");

    /// <summary>JPEG の先頭（<c>SOI</c>）の直後へ EXIF の向きを差し込む。</summary>
    /// <param name="jpeg">元の JPEG。</param>
    /// <param name="orientation">EXIF の向き（1〜8）。</param>
    /// <returns>向きを持つ JPEG。</returns>
    /// <remarks>
    /// <c>APP1</c> マーカー → 長さ → <c>Exif\0\0</c> → TIFF ヘッダー（リトルエンディアン）→
    /// IFD0（タグ 274 が 1 件）→ 次の IFD の位置（0）の順に並べる。
    /// </remarks>
    private static byte[] AddExifOrientation(byte[] jpeg, ushort orientation)
    {
        var segment = new List<byte>
        {
            0xFF, 0xE1,                         // APP1
            0x00, 0x00,                         // 長さ（後で埋める）
            0x45, 0x78, 0x69, 0x66, 0x00, 0x00, // "Exif\0\0"
            0x49, 0x49, 0x2A, 0x00,             // "II"（リトルエンディアン）と 42
            0x08, 0x00, 0x00, 0x00,             // IFD0 の位置
            0x01, 0x00,                         // エントリ数
            0x12, 0x01,                         // タグ 274（Orientation）
            0x03, 0x00,                         // 型 3（SHORT）
            0x01, 0x00, 0x00, 0x00,             // 個数
            (byte)(orientation & 0xFF), (byte)(orientation >> 8), 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00,             // 次の IFD の位置
        };

        // 長さは自身（2 バイト）を含み、マーカー（2 バイト）を含まない
        var length = segment.Count - 2;
        segment[2] = (byte)(length >> 8);
        segment[3] = (byte)(length & 0xFF);

        return [.. jpeg.AsSpan(0, 2), .. segment, .. jpeg.AsSpan(2)];
    }

    /// <summary>テスト用の画像ファイルを書き出す。</summary>
    /// <param name="width">幅（1 以上）。</param>
    /// <param name="height">高さ（1 以上）。</param>
    /// <param name="color">塗りつぶし色。</param>
    /// <param name="extension">拡張子（保存形式を決める）。</param>
    /// <returns>書き出したファイルのパス。</returns>
    private string WriteImage(int width, int height, Color color, string extension = ".png")
    {
        var path = CreateTempPath(extension);

        using var source = EsBitmap.Create(width, height, color);
        source.Save(path);

        _files.Add(path);
        return path;
    }
}
