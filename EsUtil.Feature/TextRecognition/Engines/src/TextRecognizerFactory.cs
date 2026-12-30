using EsUtil.Feature.TextRecognition.OneOcr;
using EsUtil.Feature.TextRecognition.RapidOcr;
using EsUtil.Platform.Core.Native.Win;
using EsUtil.Platform.Core.Ocr;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using EsUtil.Feature.TextRecognition.Core.Internal;

namespace EsUtil.Feature.TextRecognition.Engines;

/// <summary>文字認識のエンジンを選び、指定に応じた実装を作る（本アセンブリが単一所有する）。</summary>
/// <remarks>
/// <b>エンジンは 1 つずつ作り、使い回す</b>: 可用性の判定（Snipping Tool の照会・モデルの確認）と OneOCR の
/// パイプラインの初期化は重いため、切り替えのたびに作り直さない。<br/>
/// <b>自動は <see cref="OcrEngineChain"/></b>: <see cref="TextRecognitionEngines.FallbackOrder"/> の順に
/// 利用できるものを試す（1 つが使えなくても次のエンジンで認識する）。<br/>
/// <b>RapidOCR のモデルは同梱しない</b>: <see cref="GetRapidOcrStatus"/> で状態を確かめ、
/// <see cref="DownloadRapidOcrAsync"/> で取得する（取得先は <see cref="RapidOcrRoot"/> 配下）。<br/>
/// <b>破棄はしない</b>（RapidOCR のネイティブ資源はプロセスの寿命に合わせる。 <see cref="IDisposable"/> は持たない）。
/// </remarks>
public sealed class TextRecognizerFactory : ITextRecognizerFactory
{
    /// <summary>RapidOCR のモデルと DLL を置くフォルダーの既定の位置を取得する。</summary>
    /// <value><c>%LOCALAPPDATA%\EsUtil\ocr\rapidocr</c>。</value>
    /// <remarks>
    /// <b>アプリごとに取得し直さない</b>（同じ利用者の環境で 1 回取得すれば、どのアプリからも使える）。
    /// OneOCR のコピー先（<c>%LOCALAPPDATA%\EsUtil\ocr\oneocr</c>）と同じ規則である。
    /// </remarks>
    public static string RapidOcrRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "EsUtil",
        "ocr",
        "rapidocr");

    /// <summary>RapidOCR の既定の調整値を取得する（置き場所を利用者のデータへ向ける）。</summary>
    public static RapidOcrOptions DefaultRapidOcrOptions { get; } = new RapidOcrOptions
    {
        ModelDirectory = Path.Combine(RapidOcrRoot, "models"),
        RuntimeDirectory = Path.Combine(RapidOcrRoot, "runtime"),
    }.Normalize();

    private readonly RapidOcrOptions _rapidOcrOptions;
    private readonly Lazy<IOcrEngine> _oneOcr = new(() => new OneOcrEngine());
    private readonly Lazy<IOcrEngine> _rapidOcr;
    private readonly Lazy<IOcrEngine> _windowsOcr = new(() => new WinOcrTextRecognizer());
    private ILogger _logger;
    private TextRecognitionEngine _engine;
    private OcrEngineChain? _chain;
    private TextRecognitionEngine _chainEngine;
    private ILogger? _chainLogger;

    /// <summary>エンジンを選ぶ仕組みを初期化する。</summary>
    /// <param name="logger">試行の記録に使うロガー。 null の場合は何も記録しない。</param>
    /// <param name="rapidOcrOptions">RapidOCR の調整値。 null の場合は <see cref="DefaultRapidOcrOptions"/>。</param>
    /// <param name="engine">最初に指定するエンジン。 既定は <see cref="TextRecognitionEngine.Auto"/>。</param>
    public TextRecognizerFactory(
        ILogger? logger = null,
        RapidOcrOptions? rapidOcrOptions = null,
        TextRecognitionEngine engine = TextRecognitionEngine.Auto)
    {
        _logger = logger ?? NullLogger.Instance;
        _rapidOcrOptions = (rapidOcrOptions ?? DefaultRapidOcrOptions).Normalize();
        _rapidOcr = new Lazy<IOcrEngine>(() => new RapidOcrTextRecognizer(_rapidOcrOptions));
        _engine = engine;
    }

    /// <summary>指定するエンジンを取得または設定する。</summary>
    /// <value>既定は <see cref="TextRecognitionEngine.Auto"/>（優先順に利用できるものを試す）。</value>
    /// <remarks>
    /// <b>指定したエンジンが使えなくても例外にしない</b>: <see cref="Create"/> は利用できないエンジンを含む
    /// 試行の並びを返し、認識のときに次のエンジンへ進む（<see cref="OcrEngineChain"/>）。
    /// </remarks>
    public TextRecognitionEngine Engine
    {
        get => _engine;
        set => _engine = TextRecognitionEngines.All.Contains(value) ? value : TextRecognitionEngine.Auto;
    }

    /// <summary>実際に使うエンジンを取得する。</summary>
    /// <value>
    /// 指定が自動の場合は最初に利用できるエンジン（どれも使えない場合は <see cref="TextRecognitionEngine.Auto"/>）。
    /// 指定の場合は指定したエンジン（利用できない場合は優先順で最初に利用できるエンジン。 どれも使えない場合は指定したエンジン）。
    /// </value>
    /// <remarks><b>可用性の判定はキャッシュを使う</b>（測り直す場合は <see cref="RefreshAvailability"/> を呼ぶ）。</remarks>
    public TextRecognitionEngine ActiveEngine => ResolveActiveEngine();

    /// <summary>実際に使うエンジンの識別子を取得する。</summary>
    public string ActiveEngineId => TextRecognitionEngines.GetId(ActiveEngine);

    /// <summary>実際に使うエンジンの表示名を取得する。</summary>
    public string ActiveEngineName => TextRecognitionEngines.GetDisplayName(ActiveEngine);

    /// <summary>試行の記録に使うロガーを取得または設定する。</summary>
    /// <value>null を設定すると何も記録しない。</value>
    public ILogger Logger
    {
        get => _logger;
        set => _logger = value ?? NullLogger.Instance;
    }

    /// <summary>実際に使うエンジンの可用性を取得する。</summary>
    /// <returns>利用可否・言語・長辺の上限。 どれも使えない場合は利用できない理由を含む。</returns>
    public TextRecognitionAvailability GetAvailability() => Create().GetAvailability();

    /// <summary>すべてのエンジンの可用性を測り直し、キャッシュを更新する。</summary>
    /// <returns>測り直したあとの、実際に使うエンジンの可用性。</returns>
    /// <remarks>利用者がモデルを置いた・アプリを入れた直後に呼ぶ。</remarks>
    public TextRecognitionAvailability RefreshAvailability()
    {
        foreach (var engine in new[] { _oneOcr, _rapidOcr, _windowsOcr })
        {
            if (engine.IsValueCreated)
            {
                engine.Value.RefreshAvailability();
            }
        }

        return GetAvailability();
    }

    /// <summary>指定に応じたエンジンを作る（指定したエンジンを先頭にした試行の並び）。</summary>
    /// <returns>認識に使うエンジン。</returns>
    /// <remarks>
    /// <b>同じ実装を返し続ける</b>: 呼ぶたびに作り直すと、利用できないエンジンを「1 回だけ」記録する状態が
    /// 失われ、認識のたびに同じログが出る。<br/>
    /// <b>指定したエンジンが使えなくても例外にしない</b>: 指定を先頭にし、後ろへ優先順の残りを並べる。
    /// 認識のときに先頭が使えなければ次のエンジンへ進む（<see cref="OcrEngineChain"/>）。
    /// </remarks>
    public IOcrEngine Create() => GetChain();

    /// <summary>RapidOCR のモデルと DLL が揃っているかを取得する。</summary>
    /// <returns>揃っているかと、置き場所。</returns>
    public RapidOcrAssetStatus GetRapidOcrStatus() => RapidOcrAssets.GetStatus(_rapidOcrOptions);

    /// <summary>RapidOCR のモデルと DLL を取得する。</summary>
    /// <param name="progress">取得の進み具合（不要な場合は null）。</param>
    /// <param name="cancellationToken">処理の取り消し。</param>
    /// <returns>取得後の状態。</returns>
    /// <remarks>取得したら可用性を測り直す（次の認識から使えるようにする）。</remarks>
    public async Task<RapidOcrAssetStatus> DownloadRapidOcrAsync(
        IProgress<RapidOcrDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var status = await RapidOcrAssets.DownloadAsync(_rapidOcrOptions, progress, cancellationToken)
            .ConfigureAwait(false);

        if (_rapidOcr.IsValueCreated)
        {
            _rapidOcr.Value.RefreshAvailability();
        }

        return status;
    }

    /// <summary>エンジンの指定を、実際に使うエンジンの並びへ解決する。</summary>
    /// <returns>
    /// 自動の場合は優先順のすべて（利用できないものは認識のときに飛ばす）。
    /// 指定の場合はそのエンジンを先頭にし、後ろへ優先順の残りを並べたもの（使えないときの受け皿）。
    /// </returns>
    private IReadOnlyList<TextRecognitionEngine> ResolveOrder()
        => _engine == TextRecognitionEngine.Auto
            ? TextRecognitionEngines.FallbackOrder
            : [.. new[] { _engine }.Concat(TextRecognitionEngines.FallbackOrder.Where(e => e != _engine))];

    /// <summary>エンジンの指定に応じた試行の並びを取得する（同じ指定の間は使い回す）。</summary>
    /// <returns>試行の並び。</returns>
    /// <remarks>
    /// <b>作り直さない</b>: 呼ぶたびに作り直すと、利用できないエンジンを「1 回だけ」記録する状態が失われ、
    /// 認識のたびに同じログが出る。 指定またはロガーが変わったときだけ作り直す。
    /// </remarks>
    private OcrEngineChain GetChain()
    {
        if (_chain is null || _chainEngine != _engine || !ReferenceEquals(_chainLogger, _logger))
        {
            _chain = new OcrEngineChain(ResolveOrder().Select(CreateSingle), _logger);
            _chainEngine = _engine;
            _chainLogger = _logger;
        }

        return _chain;
    }

    /// <summary>指定した 1 つのエンジンの実装を作る。</summary>
    /// <param name="engine">対象のエンジン（自動は不可）。</param>
    /// <returns>エンジンの実装。</returns>
    private IOcrEngine CreateSingle(TextRecognitionEngine engine) => engine switch
    {
        TextRecognitionEngine.OneOcr => _oneOcr.Value,
        TextRecognitionEngine.RapidOcr => _rapidOcr.Value,
        _ => _windowsOcr.Value,
    };

    /// <summary>実際に使うエンジンを解決する。</summary>
    /// <returns>最初に利用できるエンジン（どれも使えない場合は自動なら Auto、指定なら指定したエンジン）。</returns>
    private TextRecognitionEngine ResolveActiveEngine()
    {
        foreach (var engine in ResolveOrder())
        {
            if (CreateSingle(engine).GetAvailability().IsAvailable)
            {
                return engine;
            }
        }

        return _engine == TextRecognitionEngine.Auto ? TextRecognitionEngine.Auto : _engine;
    }
}
