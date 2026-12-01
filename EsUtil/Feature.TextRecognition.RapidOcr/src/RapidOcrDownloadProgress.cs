namespace EsUtil.Feature.TextRecognition.RapidOcr;

/// <summary>RapidOCR の取得の進み具合を表す。</summary>
/// <param name="Item">取得中のファイルの名前。</param>
/// <param name="CompletedItems">取得し終えたファイルの数。</param>
/// <param name="TotalItems">取得するファイルの数。</param>
/// <param name="BytesReceived">取得中のファイルで受け取ったバイト数。</param>
/// <param name="TotalBytes">取得中のファイルの全体のバイト数（分からない場合は null）。</param>
/// <remarks>
/// <b>表示のためだけの値</b>である（取得の成否は <see cref="RapidOcrAssets.DownloadAsync"/> の戻り値で判定する）。
/// </remarks>
public sealed record RapidOcrDownloadProgress(
    string Item,
    int CompletedItems,
    int TotalItems,
    long BytesReceived,
    long? TotalBytes);
