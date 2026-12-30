using EsUtil.Platform.Core.Ocr;
using EsUtil.Feature.TextRecognition.Core.Internal;
using Microsoft.Extensions.Logging;

namespace EsUtil.Feature.TextRecognition;

/// <summary>文字認識のエンジンを選び、指定に応じた実装を作る手段を抽象化する（差し替え点）。</summary>
/// <remarks>
/// <b>本層はエンジンの実装を知らない</b>: 優先順（<see cref="TextRecognitionEngines.FallbackOrder"/>）と
/// フォールバックの規則は本層の <see cref="OcrEngineChain"/> が持ち、**エンジンの生成は本インターフェースの
/// 実装（ホストまたは別アセンブリ）が行う**。 これにより本層は OneOCR / RapidOCR の実装を参照しない
/// （Windows の OCR だけを使う利用者へ ONNX Runtime を配布しない）。<br/>
/// <b>利用できないエンジンは例外にしない</b>: <see cref="Create"/> は利用できないエンジンを含む試行の並びを
/// 返し、認識のときに次のエンジンへ進む。 可用性は <see cref="RefreshAvailability"/> で測り直す。
/// </remarks>
public interface ITextRecognizerFactory
{
    /// <summary>指定するエンジンを取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionEngine.Auto"/>（優先順に利用できるものを試す）。</value>
    TextRecognitionEngine Engine { get; set; }

    /// <summary>実際に使うエンジンを取得する。</summary>
    /// <value>指定が自動の場合は最初に利用できるエンジン（どれも使えない場合は <see cref="TextRecognitionEngine.Auto"/>）。</value>
    TextRecognitionEngine ActiveEngine { get; }

    /// <summary>実際に使うエンジンの表示名を取得する。</summary>
    /// <value>例: <c>OneOCR（Snipping Tool）</c>。</value>
    string ActiveEngineName { get; }

    /// <summary>試行の記録に使うロガーを取得または設定する。</summary>
    /// <value>null を設定すると何も記録しない。</value>
    ILogger Logger { get; set; }

    /// <summary>すべてのエンジンの可用性を測り直し、キャッシュを更新する。</summary>
    /// <returns>測り直したあとの、実際に使うエンジンの可用性。</returns>
    TextRecognitionAvailability RefreshAvailability();

    /// <summary>指定に応じたエンジンを作る（自動の場合は優先順に試す実装）。</summary>
    /// <returns>認識に使うエンジン。</returns>
    IOcrEngine Create();
}
