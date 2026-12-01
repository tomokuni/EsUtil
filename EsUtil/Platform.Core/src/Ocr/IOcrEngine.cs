namespace EsUtil.Platform.Core.Ocr;

/// <summary>差し替えできる文字認識のエンジンを表す。</summary>
/// <remarks>
/// <b>共通の入力と出力を使う</b>: 入力は <see cref="Imaging.EsReadOnlyBitmap"/> と <see cref="TextRecognitionLanguage"/>、
/// 出力は <see cref="TextRecognitionResult"/> である。 エンジンごとに型を変えないため、呼び出し側は
/// <see cref="ITextRecognizer"/> として同じ手順で扱える（機能アセンブリの <c>OcrEngineChain</c> が順に試す）。<br/>
/// <b>利用可否は値で返す</b>: 使えない環境（OS の言語が無い・モデルや DLL が無い）は例外にせず
/// <see cref="ITextRecognizer.GetAvailability"/> が「利用できない」を返す。<br/>
/// <b>可用性の判定はキャッシュする</b>: 判定は OS の照会やファイルの確認を伴うため、実装は結果を保持し、
/// <see cref="RefreshAvailability"/> が呼ばれたときだけ測り直す（規則は <see cref="OcrAvailabilityCache"/> が単一所有する）。<br/>
/// <b>ログを出さない</b>（共通基盤の規則）。 記録は呼び出し側の層が行う。
/// </remarks>
public interface IOcrEngine : ITextRecognizer
{
    /// <summary>エンジンを識別する短い名前を取得する（設定の保存・ログへ残す識別子）。</summary>
    /// <value>例: <c>oneocr</c> / <c>rapidocr</c> / <c>windows-ocr</c>。</value>
    /// <remarks>表示名ではなく<b>保存しても変わらない識別子</b>である（表示名は <see cref="DisplayName"/>）。</remarks>
    string EngineId { get; }

    /// <summary>利用者へ見せるエンジンの名前を取得する。</summary>
    /// <value>例: <c>OneOCR（Snipping Tool）</c>。</value>
    string DisplayName { get; }

    /// <summary>可用性を測り直し、キャッシュを更新する。</summary>
    /// <returns>測り直した可用性。</returns>
    /// <remarks>利用者がモデルを置いた・アプリを入れた直後に呼ぶ（通常は <see cref="ITextRecognizer.GetAvailability"/> の値を使う）。</remarks>
    TextRecognitionAvailability RefreshAvailability();
}
