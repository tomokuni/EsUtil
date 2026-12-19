using Aprillz.MewUI;
using Aprillz.MewUI.Rendering;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Ui.MewUI.Interop.Imaging;

/// <summary><see cref="EsReadOnlyBitmap"/> を MewUI の画像（<see cref="IImage"/>）として保持する結び付け。</summary>
/// <remarks>
/// <b>適用パターン</b>: Adapter + キャッシュ（コアの画素を MewUI の画像へ 1 回だけ変換する）。<br/>
/// <b>変換の費用</b>: <c>ImageSource.FromBgraPixels</c> は画素を渡して画像を作る（画素の並びはそのまま使える）。
/// 毎フレーム変換するとフレーム時間に画素数分の費用が乗るため、<b>画像が変わったときだけ変換</b>する。<br/>
/// <b>所有権</b>: 変換した <see cref="ImageSource"/> と <see cref="IImage"/> は本クラスが所有し、
/// 差し替え時と <see cref="Dispose"/> で解放する。<br/>
/// <b>利用するコントロールの寿命</b>: MewUI の要素は破棄の通知を持たないため、
/// 表示している間は本クラスが保持し続ける（プロセス終了時に OS が回収する）。
/// </remarks>
public sealed class ImageBinding : IDisposable
{
    /// <summary>変換済みの元画像（同一性の判定に使う）。</summary>
    private EsReadOnlyBitmap? _source;

    /// <summary>変換した画像の元（画素を保持する）。</summary>
    private ImageSource? _decoded;

    /// <summary>描画に渡す画像。</summary>
    private IImage? _image;

    /// <summary>表示する画像に対応する MewUI の画像を返す（必要なら変換する）。</summary>
    /// <param name="source">表示する画像。 null・破棄済みの場合は null を返す。</param>
    /// <returns>描画に渡す画像。 変換できない場合は null。</returns>
    /// <remarks>
    /// 同じ <paramref name="source"/> を渡し続ける限り変換しない（参照の同一性で判定する）。
    /// 画像が差し替わった場合だけ古い画像を解放して作り直す。
    /// </remarks>
    public IImage? Resolve(EsReadOnlyBitmap? source)
    {
        if (ReferenceEquals(_source, source))
        {
            if (_source is { IsDisposed: false })
            {
                return _image;
            }

            // 同じ参照のまま破棄された場合は保持中の変換済み画像も解放する
            ReleaseSource();
            return null;
        }

        ReleaseSource();
        _source = source;

        if (source is not { IsDisposed: false } bitmap)
        {
            return null;
        }

        // コアの画素は BGRA8888（アルファ乗算済み）であり、そのまま MewUI の画像へ渡せる
        _decoded = ImageSource.FromBgraPixels(bitmap.Width, bitmap.Height, bitmap.ReadOnlyPixels, hasAlpha: true);
        _image = _decoded.CreateImage(Application.DefaultGraphicsFactory);
        return _image;
    }

    /// <summary>元画像の一部を描画先の矩形へ描く。</summary>
    /// <param name="context">描画先のコンテキスト。</param>
    /// <param name="source">拡大元の画像。</param>
    /// <param name="crop">元画像から切り出す矩形（元画像の画素座標）。</param>
    /// <param name="destination">描画先の矩形（DIP）。</param>
    /// <param name="display">表示用の射影（寸法が拡大元と一致する場合だけ使う。 省略できる）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> が null の場合。</exception>
    public void Draw(
        IGraphicsContext context, EsReadOnlyBitmap? source, EsRectInt crop, EsRect destination, IImage? display = null)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 表示用の射影をそのまま使える場合は切り出しの変換（複製）を作らない
        var image = display is not null && source is not null && IsUsableProjection(display, source)
            ? display
            : Resolve(source);
        if (image is not { } resolved)
        {
            return;
        }

        context.ImageScaleQuality = ImageScaleQuality.Fast;
        // 3 引数版は (image, 描画先, 元矩形) の順（引数名で確認）
        context.DrawImage(
            resolved,
            destination.ToMewUIRect(),
            new Rect(crop.X, crop.Y, crop.Width, crop.Height));
    }

    private static bool IsUsableProjection(IImage display, EsReadOnlyBitmap source)
    {
        try
        {
            return EsImageDrawMath.IsSameSize(new EsSizeInt(display.PixelWidth, display.PixelHeight), source.Size);
        }
        catch (ObjectDisposedException)
        {
            // 破棄済みの射影: 寸法を取得できないため「使えないヒント」として扱う（拡大元から描く）
            return false;
        }
    }

    /// <summary>保持している画像を解放する。</summary>
    public void Dispose() => ReleaseSource();

    /// <summary>変換した画像を解放し、元画像の参照を切る。</summary>
    private void ReleaseSource()
    {
        _image?.Dispose();
        _image = null;
        _decoded?.Dispose();
        _decoded = null;
        _source = null;
    }
}
