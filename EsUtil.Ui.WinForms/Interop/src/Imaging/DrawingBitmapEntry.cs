using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Ui.WinForms.Interop.Imaging;

/// <summary>共有GDI+ビットマップとリース数を保持する内部エントリ。</summary>
internal sealed class DrawingBitmapEntry(DrawingBitmap bitmap, long memoryBytes)
{
    /// <summary>共有ビットマップ。</summary>
    public DrawingBitmap Bitmap { get; } = bitmap;

    /// <summary>GDI+ビットマップが占有する推定バイト数（行幅×高さ）。</summary>
    public long MemoryBytes { get; } = memoryBytes;

    /// <summary>現在のリース数。</summary>
    public int LeaseCount { get; set; }

    /// <summary>破棄済みかどうか。</summary>
    private int _disposed;

    /// <summary>リース数が0になったときにGDI+ビットマップを破棄する。</summary>
    public void DisposeBitmap()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Bitmap.Dispose();
    }
}
