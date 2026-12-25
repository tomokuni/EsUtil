using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Feature.CropView;

/// <summary>CropView の画像変更に伴うルーペと選択矩形の同期計画。</summary>
/// <param name="IsChanged">画像または拡大元の変更があったかどうか。</param>
/// <param name="ShouldClearSelection">選択矩形とルーペ位置を解除するかどうか。</param>
/// <param name="ShouldClearLoupeSource">ルーペの拡大元だけを解除するかどうか。</param>
/// <param name="LoupeSource">ルーペへ設定する拡大元画像。</param>
/// <param name="SourceSize">表示中の元画像のサイズ。</param>
public readonly record struct CropViewSourceChange(
    bool IsChanged,
    bool ShouldClearSelection,
    bool ShouldClearLoupeSource,
    EsReadOnlyBitmap? LoupeSource,
    EsSize SourceSize);
