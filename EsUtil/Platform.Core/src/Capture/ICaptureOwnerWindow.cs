namespace EsUtil.Platform.Core.Capture;

/// <summary>撮影中に画面から隠すオーナーウィンドウを抽象化する。</summary>
/// <remarks>
/// <see cref="CaptureOwnerScope"/>が退避と復帰の順序を単一所有し、このインターフェイスは
/// UI フレームワーク固有の退避操作だけを提供する。
/// </remarks>
public interface ICaptureOwnerWindow
{
    /// <summary>現在表示されているかどうかを取得する。</summary>
    /// <value>表示中の場合は<see langword="true"/>。</value>
    bool IsVisible { get; }

    /// <summary>現在の配置を保存し、ウィンドウを画面外へ退避する。</summary>
    void HideOffScreen();

    /// <summary><see cref="HideOffScreen"/>で保存した配置へ復帰する。</summary>
    void RestorePlacement();
}
