namespace EsUtil.Feature.TextRecognition;

/// <summary>エンジンを試した結果の種類。</summary>
public enum OcrEngineAttemptOutcome
{
    /// <summary>利用できないため試さなかった（可用性の判定で外れた）。</summary>
    Skipped = 0,

    /// <summary>認識できた（この結果を採用した）。</summary>
    Recognized = 1,

    /// <summary>試したが文字が無かった（次のエンジンへ進む）。</summary>
    NoText = 2,

    /// <summary>試したが失敗した（次のエンジンへ進む）。</summary>
    Failed = 3,
}
