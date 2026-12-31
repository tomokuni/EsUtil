namespace EsUtil.Feature.ZenHan;

/// <summary>かな約物（長音記号・読点・句点）の変換の方向を表します。</summary>
public enum ZenHanPunctuationMode
{
    /// <summary>変換しません。</summary>
    None = 0,
    /// <summary>全角を半角へ変換します。</summary>
    ToHan = 1,
    /// <summary>半角を全角へ変換します。</summary>
    ToZen = 2,
    /// <summary>対応する ASCII 文字へ変換します（例: ー → -）。</summary>
    ToAscii = 3,
}
