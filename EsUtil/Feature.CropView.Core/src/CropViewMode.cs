namespace EsUtil.Feature.CropView;

/// <summary>画像の表示と領域選択を組み合わせる複合コントロール（CropView）の動作モード。</summary>
/// <remarks>
/// 本コントロールは画像の表示（ズームビュー）の上に、選択矩形（マーキー）とルーペを重ねる。<br/>
/// - <see cref="Crop"/>: コントロール画像からの領域選択（選択矩形 + ルーペ）。<br/>
/// - <see cref="AreaSelect"/>: スクリーンからの領域選択（選択矩形 + ルーペ）。<br/>
/// - <see cref="None"/>: 画像表示のみ（選択矩形もルーペも使わない。 ズームビューとして動作する）。<br/>
/// スクリーン選択・ウィンドウ選択の機能は持たない（汎用の CropView を組み合わせる上位のコントロールが担う）。
/// </remarks>
public enum CropViewMode
{
    /// <summary>画像表示のみ（選択矩形とルーペを使わない。 ズームビューとして動作する）。</summary>
    None,

    /// <summary>コントロール画像からの領域選択（選択矩形 + ルーペ）。</summary>
    Crop,

    /// <summary>スクリーンからの領域選択（選択矩形 + ルーペ）。</summary>
    AreaSelect,
}
