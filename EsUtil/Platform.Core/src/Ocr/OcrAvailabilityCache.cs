namespace EsUtil.Platform.Core.Ocr;

/// <summary>エンジンの可用性の判定結果を保持する（単一所有）。</summary>
/// <remarks>
/// <b>判定は重い</b>: OS の言語の照会・Appx パッケージの解決・モデルのファイル確認を伴うため、毎回は測らない。<br/>
/// <b>初回だけ測る</b>: 以降は保持した値を返し、<see cref="Refresh"/> が呼ばれたときだけ測り直す
/// （利用者がモデルを置いた直後は <see cref="IOcrEngine.RefreshAvailability"/> から呼ぶ）。<br/>
/// <b>スレッドセーフ</b>: 同時に呼ばれても判定は 1 回だけ行う（読み取りはロックしない）。
/// </remarks>
public sealed class OcrAvailabilityCache
{
    private readonly Func<TextRecognitionAvailability> _probe;
    private readonly Lock _gate = new();
    private volatile TextRecognitionAvailability? _value;

    /// <summary>判定の手段を指定して初期化する（この時点では判定しない）。</summary>
    /// <param name="probe">可用性を測る処理。</param>
    /// <exception cref="ArgumentNullException"><paramref name="probe"/> が null の場合。</exception>
    public OcrAvailabilityCache(Func<TextRecognitionAvailability> probe)
    {
        ArgumentNullException.ThrowIfNull(probe);
        _probe = probe;
    }

    /// <summary>保持している可用性を取得する（初回は判定する）。</summary>
    public TextRecognitionAvailability Current => _value ?? Measure();

    /// <summary>可用性を測り直す。</summary>
    /// <returns>測り直した可用性。</returns>
    /// <remarks>測り直しに失敗した場合は「利用できない」を保持する（例外は投げない）。</remarks>
    public TextRecognitionAvailability Refresh()
    {
        lock (_gate)
        {
            _value = null;
        }

        return Measure();
    }

    /// <summary>可用性を測り、結果を保持する。</summary>
    /// <returns>測った可用性。</returns>
    private TextRecognitionAvailability Measure()
    {
        if (_value is { } cached)
        {
            return cached;
        }

        lock (_gate)
        {
            if (_value is { } locked)
            {
                return locked;
            }

            TextRecognitionAvailability measured;
            try
            {
                measured = _probe();
            }
            catch (Exception ex) when (EsErrors.IsRecoverable(ex))
            {
                // 判定そのものが失敗する環境（OS の機能の欠落など）は「利用できない」として扱う
                measured = TextRecognitionAvailability.CreateUnavailable(
                    reason: $"可用性の判定に失敗しました（{ex.GetType().Name}）");
            }

            _value = measured;
            return measured;
        }
    }
}
