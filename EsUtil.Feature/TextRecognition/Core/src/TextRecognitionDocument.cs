using System.Collections.Immutable;
using System.Text;
using System.Text.Json.Serialization;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の結果（<c>&lt;name&gt;.ocr.json</c> の内容）。</summary>
/// <remarks>
/// <b>画像の寸法を持つ</b>: 位置は元画像ピクセルであり、別の大きさの画像へ読み込むと位置がずれる。<br/>
/// <b>画像そのものは持たない</b>（結果は画像へ焼き込まない）。<br/>
/// <b>行の文字列は保存する</b>: 後から結果を参照できるようにするため、単語の並びから組み立てた行の文字列も残す
/// （単語の位置も残すため、表示の再現と文字列の参照の両方に使える）。
/// </remarks>
public sealed record TextRecognitionDocument
{
    /// <summary>現在の JSON スキーマの版を取得する。</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>行を連結する区切り（表示とクリップボードで同じ改行を使う）。</summary>
    private const string LineSeparator = "\r\n";

    /// <summary>スキーマの版を取得する。</summary>
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>元画像の幅（ピクセル）を取得する。</summary>
    public int ImageWidth { get; init; }

    /// <summary>元画像の高さ（ピクセル）を取得する。</summary>
    public int ImageHeight { get; init; }

    /// <summary>実際に使われた言語のタグを取得する。</summary>
    public string LanguageTag { get; init; } = "";

    /// <summary>認識に使ったエンジンの名前を取得する。</summary>
    public string Engine { get; init; } = "";

    /// <summary>認識した行の並びを取得する（上から下の順）。</summary>
    public ImmutableArray<TextRecognitionDocumentLine> Lines { get; init; } = [];

    /// <summary>対象の画像の大きさを取得する。</summary>
    /// <value>元画像ピクセルの大きさ。</value>
    /// <remarks>幅と高さから導く値のため JSON には書かない（保存形式は <see cref="ImageWidth"/> / <see cref="ImageHeight"/> が単一所有する）。</remarks>
    [JsonIgnore]
    public EsSize ImageSize => new(ImageWidth, ImageHeight);

    /// <summary>認識した文字列（行を改行で連結したもの）を取得する。</summary>
    /// <value>行が無い場合は空文字。</value>
    /// <remarks>幅と高さから導く値のため JSON には書かない（行の文字列は <see cref="Lines"/> が単一所有する）。</remarks>
    [JsonIgnore]
    public string Text
    {
        get
        {
            if (Lines.IsDefaultOrEmpty)
            {
                return "";
            }

            var builder = new StringBuilder();
            for (var i = 0; i < Lines.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(LineSeparator);
                }

                builder.Append(Lines[i].Text);
            }

            return builder.ToString();
        }
    }

    /// <summary>空の結果で初期化する（JSON の読み込み用）。</summary>
    public TextRecognitionDocument()
    {
    }

    /// <summary>画像の寸法・言語・エンジン・行を指定して初期化する。</summary>
    /// <param name="imageWidth">元画像の幅（ピクセル）。</param>
    /// <param name="imageHeight">元画像の高さ（ピクセル）。</param>
    /// <param name="languageTag">実際に使われた言語のタグ。</param>
    /// <param name="engine">認識に使ったエンジンの名前。</param>
    /// <param name="lines">認識した行の並び。</param>
    public TextRecognitionDocument(
        int imageWidth,
        int imageHeight,
        string languageTag,
        string engine,
        ImmutableArray<TextRecognitionDocumentLine> lines)
    {
        ImageWidth = imageWidth;
        ImageHeight = imageHeight;
        LanguageTag = languageTag;
        Engine = engine;
        Lines = lines;
    }
}
