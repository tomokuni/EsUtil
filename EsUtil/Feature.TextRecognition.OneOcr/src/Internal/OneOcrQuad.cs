using System.Runtime.InteropServices;

namespace EsUtil.Feature.TextRecognition.OneOcr.Internal;

/// <summary>oneocr.dll が返す 4 点の外接枠（左上・右上・右下・左下の順）。</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct OneOcrQuad
{
    /// <summary>1 点目の X。</summary>
    public float X1;

    /// <summary>1 点目の Y。</summary>
    public float Y1;

    /// <summary>2 点目の X。</summary>
    public float X2;

    /// <summary>2 点目の Y。</summary>
    public float Y2;

    /// <summary>3 点目の X。</summary>
    public float X3;

    /// <summary>3 点目の Y。</summary>
    public float Y3;

    /// <summary>4 点目の X。</summary>
    public float X4;

    /// <summary>4 点目の Y。</summary>
    public float Y4;
}
