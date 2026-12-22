using EsUtil.Platform.Core.Imaging;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Ui.WinForms.Interop.Imaging;

/// <summary>コア画像から共有するGDI+ビットマップのライフサイクルを管理する。</summary>
/// <remarks>
/// 同一の <see cref="EsReadOnlyBitmap"/> を複数のコントロールへ渡しても GDI+ ビットマップは1つだけを共有する。<br/>
/// リースが0になった時点で共有ビットマップを破棄し、不要な保持を解消する。
/// </remarks>
public sealed class DrawingBitmapLease : IDisposable
{
    /// <summary>リースが参照するコア画像。</summary>
    private readonly EsReadOnlyBitmap _source;

    /// <summary>共有ビットマップと保持状態。</summary>
    private readonly DrawingBitmapEntry _entry;

    /// <summary>破棄済みかどうか（0=有効、1=破棄済み）。</summary>
    private int _disposed;

    /// <summary>共有ビットマップのリースを初期化する。</summary>
    internal DrawingBitmapLease(EsReadOnlyBitmap source, DrawingBitmapEntry entry)
    {
        _source = source;
        _entry = entry;
    }

    /// <summary>共有GDI+ビットマップ。</summary>
    public DrawingBitmap Bitmap
    {
        get
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
            return _entry.Bitmap;
        }
    }

    /// <summary>GDI+ビットマップが占有する推定バイト数（行幅×高さ）。</summary>
    public long RetainedMemoryBytes => _entry.MemoryBytes;

    /// <summary>リースを解放し、最後の利用者だけが共有ビットマップを破棄する。</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        EsBitmapDrawingInterop.ReleaseDrawingBitmap(_source, _entry);
    }
}
