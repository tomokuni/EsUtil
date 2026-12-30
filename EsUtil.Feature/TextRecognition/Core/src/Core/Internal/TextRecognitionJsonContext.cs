using System.Text.Json.Serialization;

namespace EsUtil.Feature.TextRecognition.Core.Internal;

/// <summary>文字認識の JSON ソース生成コンテキスト（Native AOT / トリミング対応）。</summary>
/// <remarks>
/// <b>反射ベースの直列化を使わない</b>: 反射はトリミングでプロパティが削除され、保存した結果が空になる。
/// </remarks>
[JsonSerializable(typeof(TextRecognitionDocument))]
internal sealed partial class TextRecognitionJsonContext : JsonSerializerContext;
