namespace EsUtil.Feature.TextRecognition;

/// <summary>エンジンを順に試したときの 1 回分の結果を表す。</summary>
/// <param name="EngineId">試したエンジンの識別子。</param>
/// <param name="Outcome">試した結果。</param>
/// <remarks>
/// <b>どのエンジンが読んだかを残す</b>ため、利用者へ「自動で選ばれたエンジン」を示したり、ログへ残したりできる。
/// </remarks>
public sealed record OcrEngineAttempt(string EngineId, OcrEngineAttemptOutcome Outcome);
