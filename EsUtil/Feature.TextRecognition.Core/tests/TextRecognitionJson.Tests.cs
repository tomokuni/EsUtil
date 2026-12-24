using System.Collections.Immutable;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Ocr;
using Xunit;
using EsUtil.Feature.TextRecognition.Core.Internal;

namespace EsUtil.Feature.TextRecognition.Core.Tests;

/// <summary><see cref="TextRecognitionJson"/> の検証。</summary>
public sealed class TextRecognitionJsonTests
{
    private static TextRecognitionDocument CreateDocument()
        => new(
            640,
            480,
            "ja",
            "Windows.Media.Ocr",
            ImmutableArray.Create(
                new TextRecognitionDocumentLine(
                    "文字認識",
                    new EsRectInt(10, 20, 120, 30),
                    ImmutableArray.Create(
                        new TextRecognitionWord("文字", new EsRectInt(10, 20, 60, 30)),
                        new TextRecognitionWord("認識", new EsRectInt(70, 20, 60, 30))))));

    /// <summary>画像のパスから結果ファイルのパスを求めることを確認する（拡張子を置き換える）。</summary>
    [Fact]
    internal void GetDocumentPath_replaces_extension()
    {
        var path = TextRecognitionJson.GetDocumentPath(Path.Combine("dir", "shot.png"));

        Assert.Equal(Path.Combine("dir", "shot.ocr.json"), path);
    }

    /// <summary>拡張子が無い画像でも結果ファイルのパスを求められることを確認する。</summary>
    [Fact]
    internal void GetDocumentPath_works_without_extension()
    {
        var path = TextRecognitionJson.GetDocumentPath("shot");

        Assert.Equal("shot.ocr.json", path);
    }

    /// <summary>付随ファイルかを名前の規則で判定することを確認する。</summary>
    [Theory]
    [InlineData("shot.ocr.json", true)]
    [InlineData("shot.OCR.JSON", true)]
    [InlineData("shot.png", false)]
    [InlineData("shot.annotations.json", false)]
    internal void IsCompanionFile_checks_suffix(string name, bool expected)
        => Assert.Equal(expected, TextRecognitionJson.IsCompanionFile(name));

    /// <summary>直列化と読み込みで内容が保たれることを確認する。</summary>
    [Fact]
    internal void Serialize_round_trips()
    {
        var document = CreateDocument();

        var json = TextRecognitionJson.Serialize(document);
        var loaded = TextRecognitionJson.Deserialize(json);

        Assert.Equal(document.ImageWidth, loaded.ImageWidth);
        Assert.Equal(document.ImageHeight, loaded.ImageHeight);
        Assert.Equal("ja", loaded.LanguageTag);
        Assert.Equal("Windows.Media.Ocr", loaded.Engine);
        Assert.Equal("文字認識", Assert.Single(loaded.Lines).Text);
        Assert.Equal(new EsRectInt(10, 20, 120, 30), loaded.Lines[0].Bounds);
        Assert.Equal(2, loaded.Lines[0].Words.Length);
    }

    /// <summary>未知の項目があっても読めることを確認する。</summary>
    [Fact]
    internal void Deserialize_ignores_unknown_properties()
    {
        var json = """
            {
              "schemaVersion": 1,
              "imageWidth": 10,
              "imageHeight": 10,
              "languageTag": "ja",
              "engine": "e",
              "unknown": true,
              "lines": []
            }
            """;

        var document = TextRecognitionJson.Deserialize(json);

        Assert.Equal(10, document.ImageWidth);
        Assert.Empty(document.Lines);
    }

    /// <summary>保存したファイルが UTF-8（BOM なし）であることを確認する。</summary>
    [Fact]
    internal void Save_writes_utf8_without_bom()
    {
        var directory = Path.Combine(Path.GetTempPath(), "EsUtilTextRecognition_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var imagePath = Path.Combine(directory, "shot.png");
            var core = new TextRecognitionCore(new FakeRecognizer());

            core.SaveForImage(imagePath, CreateDocument());

            var documentPath = TextRecognitionJson.GetDocumentPath(imagePath);
            Assert.True(File.Exists(documentPath));
            var bytes = File.ReadAllBytes(documentPath);
            Assert.False(bytes is [0xEF, 0xBB, 0xBF, ..]);
            Assert.True(core.TryLoadForImage(imagePath, out var loaded));
            Assert.Equal("文字認識", Assert.Single(loaded!.Lines).Text);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>テスト用の認識器（言語を持たない）。</summary>
    private sealed class FakeRecognizer : EsUtil.Platform.Core.Ocr.ITextRecognizer
    {
        /// <inheritdoc />
        public string EngineName => "test";

        /// <inheritdoc />
        public int MaxImageDimension => 10000;

        /// <inheritdoc />
        public TextRecognitionAvailability GetAvailability() => TextRecognitionAvailability.CreateUnavailable();

        /// <inheritdoc />
        public Task<TextRecognitionResult?> RecognizeAsync(
            EsUtil.Platform.Core.Imaging.EsReadOnlyBitmap image,
            TextRecognitionLanguage language,
            CancellationToken cancellationToken = default)
            => Task.FromResult<TextRecognitionResult?>(null);
    }
}
