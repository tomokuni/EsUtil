namespace EsUtil.Platform.Core.Native.Win;

/// <summary>クリップボードのシーケンス番号を監視し、内容の変更を検出するクラス。</summary>
/// <remarks>提供機能: <br/>
/// - 前回確認時からのシーケンス番号の変化による内容変更の検出<br/><br/>
/// 特徴: <br/>
/// - シーケンス番号の読み取りを関数として受け取り、UI フレームワーク・タイマーに依存しない<br/>
/// - ポーリング間隔（タイマー）は呼び出し側が決めるため、ヘッドレスで単体テスト可能</remarks>
/// <param name="readSequence">現在のクリップボードシーケンス番号を取得する関数。</param>
public sealed class WinClipboardChangeDetector(Func<uint> readSequence)
{
    /// <summary>推奨するポーリング間隔（ミリ秒）。</summary>
    /// <value>250 ミリ秒。人の操作に対する追従性と CPU 負荷のバランスからこの値とします。</value>
    /// <remarks>各 UI のクリップボード監視タイマーが共有する単一所有元です。</remarks>
    public const int RecommendedPollIntervalMilliseconds = 250;

    /// <summary>現在のクリップボードシーケンス番号を取得する関数。</summary>
    private readonly Func<uint> _readSequence = readSequence;

    /// <summary>前回確認時のクリップボードシーケンス番号。</summary>
    private uint _lastSequence = readSequence();

    /// <summary>前回の確認からクリップボードの内容が変化したかを判定します。</summary>
    /// <returns>変化している場合は true。</returns>
    public bool HasChanged()
    {
        var current = _readSequence();
        if (current == _lastSequence)
            return false;

        _lastSequence = current;
        return true;
    }
}
