namespace EsUtil.Feature.AreaSelector;

/// <summary>領域選択の複合コントロール（AreaSelector）の動作モード。</summary>
/// <remarks>
/// ホストは用途に応じて本モードを設定するだけで、内包コントロールの有効・無効と入力の可否が切り替わる。<br/>
/// <br/>
/// - <see cref="Select"/>: ドラッグによる選択矩形を使う（ルーペは <see cref="AreaSelectorOptions.ShowLoupe"/> が true のときだけ表示する）。<br/>
/// - <see cref="Highlight"/>: 既定領域（<c>HighlightSourceRect</c>）のハイライト表示のみ（入力なし・選択矩形なし・ルーペなし）。
/// </remarks>
public enum AreaSelectorMode
{
    /// <summary>ドラッグ選択（選択矩形 + ドラッグハンドル + ルーペ）。</summary>
    Select,

    /// <summary>ハイライト表示（既定領域の強調表示のみ。 入力を受け取らず、選択矩形・ルーペを使わない）。</summary>
    Highlight,
}