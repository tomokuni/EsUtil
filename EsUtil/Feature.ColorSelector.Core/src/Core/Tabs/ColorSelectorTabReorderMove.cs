namespace EsUtil.Feature.ColorSelector.Core.Tabs;

/// <summary>設定タブの行の並び替えで、1 回の移動操作の結果。</summary>
/// <param name="HasStarted">この操作でドラッグが開始された（しきい値を初めて超えた）場合は <see langword="true"/>。</param>
/// <param name="HasMoved">行の位置が変わった場合は <see langword="true"/>。</param>
/// <param name="FromIndex">移動前の行の位置。 移動していない場合は -1。</param>
/// <param name="ToIndex">移動後の行の位置。 移動していない場合は -1。</param>
public readonly record struct ColorSelectorTabReorderMove(bool HasStarted, bool HasMoved, int FromIndex, int ToIndex)
{
    /// <summary>何も起きなかった結果。</summary>
    public static ColorSelectorTabReorderMove None => new(false, false, -1, -1);
}
