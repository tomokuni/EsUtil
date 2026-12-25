namespace EsUtil.Feature.ZenHan;

/// <summary>かな（半角カナ・全角カタカナ・全角ひらがな）の変換の方向を表します。</summary>
public enum ZenHanKanaConversionMode
{
    /// <summary>変換しません。</summary>
    None = 0,
    /// <summary>全角かなを半角カナへ変換します。</summary>
    ToHan = 1,
    /// <summary>半角カナ・全角ひらがなを全角カタカナへ変換します。</summary>
    ToZenKatakana = 2,
    /// <summary>半角カナ・全角カタカナを全角ひらがなへ変換します。</summary>
    ToZenHiragana = 3,
}
