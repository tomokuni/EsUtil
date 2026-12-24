namespace EsUtil.Feature.ColorSelector.Core.Internal;

/// <summary>カラーピッカーの操作中のログ抑止と、閉じたときの変更前後の色（1 操作 1 行の記録）を扱うセッション。</summary>
/// <remarks>
/// <b>操作の単位で記録する</b>: ピッカーは色を動かすたびに値が変わるため、変更のたびに記録すると
/// ログが多すぎる。 開いた時点の色を覚え、閉じたときの色との組を 1 回だけ返す。<br/>
/// <b>リアルタイム変更の抑止は <see cref="RunSuppressed"/> が例外時も解除する</b>。
/// </remarks>
internal sealed class ColorSelectorPickerLogSession
{
    private string? _startColor;

    /// <summary>操作中の変更ログを抑止しているかどうかを取得する。</summary>
    /// <value>抑止している間は <see langword="true"/>。</value>
    public bool IsLogSuppressed { get; private set; }

    /// <summary>ピッカーの操作が記録待ちかどうかを取得する。</summary>
    /// <value>開いた時点の色を保持している間は <see langword="true"/>。</value>
    public bool IsActive => _startColor is not null;

    /// <summary>ピッカーを開いた時点の色を記録する。</summary>
    /// <param name="startColor">開いた時点の色（保存値）。</param>
    public void Begin(string? startColor) => _startColor = startColor;

    /// <summary>指定した処理の間、変更のログを抑止する。</summary>
    /// <param name="action">実行する処理。</param>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> が null の場合。</exception>
    public void RunSuppressed(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        var previous = IsLogSuppressed;
        IsLogSuppressed = true;
        try
        {
            action();
        }
        finally
        {
            IsLogSuppressed = previous;
        }
    }

    /// <summary>ピッカーを閉じたときの変更前後の色を取り出す。</summary>
    /// <param name="currentColor">閉じた時点の色（保存値）。</param>
    /// <param name="startColor">開いた時点の色。</param>
    /// <param name="endColor">閉じた時点の色。</param>
    /// <returns>記録待ちの操作がある場合は <see langword="true"/>。 取り出した後は記録待ちを解除する。</returns>
    public bool TryComplete(string? currentColor, out string? startColor, out string? endColor)
    {
        if (_startColor is not { } start)
        {
            startColor = null;
            endColor = null;
            return false;
        }

        startColor = start;
        endColor = currentColor;
        _startColor = null;
        return true;
    }

    /// <summary>記録待ちの操作を解除する。</summary>
    public void Reset() => _startColor = null;
}