using System.Runtime.InteropServices;

namespace EsUtil.Feature.TextRecognition.OneOcr.Internal;

/// <summary>oneocr.dll へ渡す画像（BGRA の連続したピクセル）を表す。</summary>
/// <remarks>レイアウトは Snipping Tool のネイティブ API が要求する形に合わせる（<c>t=3</c> は BGRA を表す）。</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct OneOcrImage
{
    /// <summary>ピクセルの形式（BGRA は <c>3</c>）。</summary>
    public int Type;

    /// <summary>幅（ピクセル）。</summary>
    public int Columns;

    /// <summary>高さ（ピクセル）。</summary>
    public int Rows;

    /// <summary>予約（<c>0</c>）。</summary>
    public int Reserved;

    /// <summary>1 行のバイト数。</summary>
    public long Step;

    /// <summary>ピクセルの先頭。</summary>
    public nint Data;
}
