using EsUtil.Feature.Marquee;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Feature.CropView.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Feature.CropView;

/// <summary>CropView の設定・画像・内包コントロールへ適用する値をまとめた状態管理クラス。</summary>
/// <remarks>
/// UI 層はフレームワーク固有の画像・子コントロールへ写して適用するだけにし、
/// 設定から子コントロールへ解決する判断と、画像変更時にルーペと選択を同期する判断を本型へ集約する。
/// </remarks>
public sealed class CropViewSession
{
    /// <summary>ログの出力先（未設定は出力なし）。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>現在の設定。</summary>
    private CropViewOptions _options = CropViewOptions.Default;

    /// <summary>現在の選択矩形の外観。</summary>
    private MarqueeAppearance _appearance = MarqueeAppearance.Default;

    /// <summary>ルーペの拡大元画像。</summary>
    private EsReadOnlyBitmap? _loupeSource;

    /// <summary>表示中の元画像のサイズ。</summary>
    private EsSize _sourceSize;

    /// <summary>表示する画像があるかどうか。</summary>
    private bool _hasSource;

    /// <summary>ログの出力先を取得または設定する。</summary>
    public ILogger Logger
    {
        get => _log;
        set => _log = value ?? NullLogger.Instance;
    }

    /// <summary>ログの接頭辞を取得または設定する。</summary>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
        }
    }

    private string? _logPrefix;

    /// <summary>現在の設定を取得する。</summary>
    public CropViewOptions Options => _options;

    /// <summary>現在の選択矩形の外観を取得する。</summary>
    public MarqueeAppearance MarqueeAppearance => _appearance;

    /// <summary>ルーペの拡大元画像を取得する。</summary>
    public EsReadOnlyBitmap? LoupeSource => _loupeSource;

    /// <summary>表示中の元画像のサイズを取得する。</summary>
    public EsSize SourceSize => _sourceSize;

    /// <summary>設定と外観を更新し、内包コントロールへ適用する値を解決する。</summary>
    /// <param name="options">設定。 null 不可。</param>
    /// <param name="appearance">選択矩形の外観。 null 不可。</param>
    /// <returns>内包コントロールへ適用する値。</returns>
    public CropViewChildValues SetOptions(CropViewOptions options, MarqueeAppearance appearance)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(appearance);

        var previousOptions = _options;
        _options = options;
        _appearance = appearance;
        Logger.LogSettingChanged(
            nameof(CropViewOptions.IsSelectionEnabled),
            previousOptions.IsSelectionEnabled.ToString(),
            options.IsSelectionEnabled.ToString(),
            prefix: _logPrefix);
        Logger.LogSettingChanged(
            nameof(CropViewOptions.ShowLoupe),
            previousOptions.ShowLoupe.ToString(),
            options.ShowLoupe.ToString(),
            prefix: _logPrefix);
        return CropViewChildValues.Resolve(_options, _appearance);
    }

    /// <summary>表示する画像を更新し、ルーペと選択の同期計画を返す。</summary>
    /// <param name="loupeSource">ルーペの拡大元画像。 画像がない場合またはUI表示がコア画像へ変換できない場合は null。</param>
    /// <param name="sourceSize">表示中の元画像のサイズ。</param>
    /// <returns>画像とルーペ・選択の同期計画。</returns>
    public CropViewSourceChange SetSource(
        EsReadOnlyBitmap? loupeSource,
        EsSize sourceSize)
    {
        var previousSize = _sourceSize;
        var hasSource = sourceSize.Width > 0
            && sourceSize.Height > 0;
        var loupeChanged = !ReferenceEquals(_loupeSource, loupeSource);
        var sizeChanged = _sourceSize != sourceSize;
        var hasSourceChanged = _hasSource != hasSource;
        var isChanged = loupeChanged || sizeChanged || hasSourceChanged;

        _loupeSource = loupeSource;
        _sourceSize = hasSource ? sourceSize : default;
        _hasSource = hasSource;

        Logger.LogSourceChanged(previousSize, _sourceSize, prefix: _logPrefix);

        return new CropViewSourceChange(
            isChanged,
            !hasSource,
            loupeSource is null,
            loupeSource,
            _sourceSize);
    }
}
