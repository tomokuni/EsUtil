using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Platform.Core.Ocr;

/// <summary>画像から文字を認識する手段を抽象化する。</summary>
/// <remarks>
/// <b>差し替え点である</b>（OS の実装とテスト用の偽実装を入れ替える）。 実装は <see cref="Native.Win.WinOcrTextRecognizer"/>。<br/>
/// <b>失敗を例外にしない</b>: 言語が無い場合は <see cref="GetAvailability"/> が「利用できない」を返し、
/// <see cref="RecognizeAsync"/> は <see langword="null"/> を返す（回復できる状態は値で表す）。<br/>
/// <b>ログを出さない</b>: 本層（共通基盤）は外部パッケージを参照しないため <c>ILogger</c> を扱えない。
/// 記録は呼び出し側の層が行う。
/// </remarks>
public interface ITextRecognizer
{
    /// <summary>認識に使うエンジンの名前を取得する（保存する結果へ残す識別子）。</summary>
    /// <value>例: <c>Windows.Media.Ocr</c>。</value>
    string EngineName { get; }

    /// <summary>認識できる画像の長辺の上限を取得する。</summary>
    /// <value>ピクセル。 0 は上限なしを表す。</value>
    int MaxImageDimension { get; }

    /// <summary>認識を実行できるかどうかと、使える言語を取得する。</summary>
    /// <returns>利用可否・言語・長辺の上限。</returns>
    TextRecognitionAvailability GetAvailability();

    /// <summary>画像を指定した言語で認識する。</summary>
    /// <param name="image">認識する画像（読み取り専用）。 破棄は呼び出し側が行う。</param>
    /// <param name="language">使う言語（<see cref="GetAvailability"/> の言語から選ぶ）。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>認識結果。 言語を解決できない場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="image"/> または <paramref name="language"/> が null の場合。</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> が取り消された場合。</exception>
    Task<TextRecognitionResult?> RecognizeAsync(
        EsReadOnlyBitmap image,
        TextRecognitionLanguage language,
        CancellationToken cancellationToken = default);
}
