namespace EsUtil.Feature.ZenHan;

/// <summary>特殊文字（タブ・改行・連続スペース）の変換の方向を表します。</summary>
public enum ZenHanSpecialConversionMode
{
    /// <summary>変換しません。</summary>
    None = 0,
    /// <summary>該当する文字を除去します。</summary>
    Remove = 1,
    /// <summary>半角スペースへ変換します。</summary>
    ToHanSpace = 2,
    /// <summary>全角スペースへ変換します。</summary>
    ToZenSpace = 3,
}
