namespace EsUtil.Feature.ZenHan;

/// <summary>文字種別ごとの全角・半角変換の方向を表します。</summary>
public enum ZenHanConversionMode
{
    /// <summary>変換しません。</summary>
    None = 0,
    /// <summary>全角文字を半角文字へ変換します。</summary>
    ToHan = 1,
    /// <summary>半角文字を全角文字へ変換します。</summary>
    ToZen = 2,
}
