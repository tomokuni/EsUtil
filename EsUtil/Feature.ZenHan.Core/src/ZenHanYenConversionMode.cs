namespace EsUtil.Feature.ZenHan;

/// <summary>バックスラッシュ・円記号の変換先を表します。</summary>
public enum ZenHanYenConversionMode
{
    /// <summary>変換しません。</summary>
    None = 0,
    /// <summary>半角バックスラッシュ（\）へ変換します。</summary>
    ToHanBackslash = 1,
    /// <summary>全角バックスラッシュ（＼）へ変換します。</summary>
    ToZenBackslash = 2,
    /// <summary>半角円記号（¥）へ変換します。</summary>
    ToHanYen = 3,
    /// <summary>全角円記号（￥）へ変換します。</summary>
    ToZenYen = 4,
}
