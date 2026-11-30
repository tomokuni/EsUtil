using System.Text;
using System.Text.Json;
using EsUtil.Feature.TextRecognition.Core.Internal;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識の結果の JSON（<c>&lt;name&gt;.ocr.json</c>）の読み書き（単一所有）。</summary>
/// <remarks>
/// <b>書式は本クラスが単一所有する</b>: 4 つの UI 版・アプリが同じ書式で保存する
/// （UI ごとに書くと、片方で保存した結果が他方で読めない）。<br/>
/// <b>ソース生成 + 明示の変換器を使う</b>（反射を使わない。 Native AOT / トリミングでも動く）。<br/>
/// <b>未知の項目は無視し、欠落した項目は既定値として読む</b>（1 件の破損でファイル全体を失わない）。
/// </remarks>
public static class TextRecognitionJson
{
    /// <summary>結果ファイルの拡張子（元画像のファイル名の拡張子を置き換える）を取得する。</summary>
    /// <value>例: <c>screenshot.png</c> → <c>screenshot.ocr.json</c>。</value>
    public const string FileSuffix = ".ocr.json";

    /// <summary>本ライブラリが読み書きする JSON のオプション（インデントあり・変換器は固定）。</summary>
    private static readonly JsonSerializerOptions s_options = CreateOptions();

    /// <summary>文字認識の結果を JSON 文字列へ変換する。</summary>
    /// <param name="document">対象の結果。</param>
    /// <returns>JSON 文字列（UTF-8 の BOM 無しでファイルへ書ける）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    public static string Serialize(TextRecognitionDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return JsonSerializer.Serialize(document, s_options.GetTypeInfo(typeof(TextRecognitionDocument)));
    }

    /// <summary>JSON 文字列から文字認識の結果を読み込む。</summary>
    /// <param name="json">JSON 文字列。</param>
    /// <returns>読み込んだ結果。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> が null の場合。</exception>
    /// <exception cref="JsonException">JSON として解釈できない場合。</exception>
    public static TextRecognitionDocument Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return JsonSerializer.Deserialize(json, s_options.GetTypeInfo(typeof(TextRecognitionDocument))) as TextRecognitionDocument
            ?? new TextRecognitionDocument();
    }

    /// <summary>元画像のパスから結果ファイルのパスを求める。</summary>
    /// <param name="imagePath">元画像のパス（例: <c>…\screenshot.png</c>）。</param>
    /// <returns>結果ファイルのパス（例: <c>…\screenshot.ocr.json</c>）。</returns>
    /// <remarks>
    /// <b>拡張子を置き換える</b>: 注釈ファイル（<c>screenshot.annotations.json</c>）と同じく
    /// <c>&lt;ファイル名&gt;.ocr.json</c> にする。 元画像の拡張子を残すと
    /// <c>screenshot.png.ocr.json</c> になり、1 枚の画像に対する付随ファイルの名前が揃わない。
    /// </remarks>
    /// <exception cref="ArgumentException"><paramref name="imagePath"/> が空白の場合。</exception>
    public static string GetDocumentPath(string imagePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);

        var directory = Path.GetDirectoryName(imagePath);
        var name = Path.GetFileNameWithoutExtension(imagePath) + FileSuffix;

        return string.IsNullOrEmpty(directory) ? name : Path.Combine(directory, name);
    }

    /// <summary>指定したパスが文字認識の付随ファイルかどうかを判定する。</summary>
    /// <param name="path">判定するパス。</param>
    /// <returns>付随ファイルの場合は <see langword="true"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> が null の場合。</exception>
    /// <remarks>
    /// <b>元画像の一覧から付随ファイルを除くために使う</b>。 判定は名前の規則だけで行う（ファイルの存在は問わない）。
    /// </remarks>
    public static bool IsCompanionFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Path.GetFileName(path).EndsWith(FileSuffix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>結果ファイルを読み込む（ファイル入出力は <see cref="TextRecognitionCore"/> が公開する）。</summary>
    /// <param name="documentPath">結果ファイルのパス。</param>
    /// <returns>読み込んだ結果。</returns>
    /// <exception cref="ArgumentException"><paramref name="documentPath"/> が空白の場合。</exception>
    /// <exception cref="IOException">ファイルを読めない場合。</exception>
    /// <exception cref="JsonException">JSON として解釈できない場合。</exception>
    /// <remarks>文字コードは UTF-8（BOM の有無は問わない）。 書式の解釈は <see cref="Deserialize"/> が単一所有する。</remarks>
    internal static TextRecognitionDocument Load(string documentPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentPath);
        return Deserialize(File.ReadAllText(documentPath, Encoding.UTF8));
    }

    /// <summary>結果ファイルを書き出す（ファイル入出力は <see cref="TextRecognitionCore"/> が公開する）。</summary>
    /// <param name="documentPath">結果ファイルのパス。</param>
    /// <param name="document">書き出す結果。</param>
    /// <exception cref="ArgumentException"><paramref name="documentPath"/> が空白の場合。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> が null の場合。</exception>
    /// <exception cref="IOException">ファイルへ書けない場合。</exception>
    /// <remarks>文字コードは UTF-8（BOM なし）である。 書式は <see cref="Serialize"/> が単一所有する。</remarks>
    internal static void Save(string documentPath, TextRecognitionDocument document)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentPath);
        ArgumentNullException.ThrowIfNull(document);

        File.WriteAllText(documentPath, Serialize(document), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    /// <summary>JSON のオプションを生成する。</summary>
    /// <returns>読み書きに使うオプション（読み取り専用）。</returns>
    /// <remarks>
    /// <b>変換器はインスタンスで渡す</b>: 属性で型を指定する方式は、変換器の生成に反射を使うため
    /// Native AOT で警告になる（注釈ファイルと同じ方針）。
    /// </remarks>
    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            PropertyNameCaseInsensitive = true,
            TypeInfoResolver = TextRecognitionJsonContext.Default,
        };

        options.Converters.Add(new EsRectIntJsonConverter());
        options.MakeReadOnly();
        return options;
    }
}
