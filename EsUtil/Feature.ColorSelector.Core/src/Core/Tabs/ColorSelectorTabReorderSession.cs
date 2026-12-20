using EsUtil.Feature.ColorSelector.Core.Layout;
namespace EsUtil.Feature.ColorSelector.Core.Tabs;

/// <summary>設定タブの行のドラッグによる並び替えの状態（押下・しきい値・移動先・確定・取消）を扱うセッション。</summary>
/// <remarks>
/// <b>UI は見た目だけを扱う</b>: ポインターのキャプチャ、行の付け替え、ドラッグ中の行の透過度は UI が行う。
/// どの行を掴んでいるか、しきい値を超えたか、移動先の位置、並び順の更新と確定の可否は本クラスが単一所有する。<br/>
/// <b>座標は設定タブの行の並びの中での縦位置（DIP）で渡す</b>: 行の高さと行間は
/// <see cref="ColorSelectorMetrics.SettingsRowHeight"/> と <see cref="ColorSelectorMetrics.SettingsRowSpacing"/>、
/// しきい値は <see cref="EsUtil.Platform.Core.Input.DragThreshold.DefaultDistance"/> を使う。
/// </remarks>
public sealed class ColorSelectorTabReorderSession
{
    private readonly List<string> _order;
    private string[]? _orderBeforeDrag;
    private int _index = -1;
    private double _startY;
    private bool _isDragging;

    /// <summary>並び替えの対象になる行の識別子を指定してセッションを作る。</summary>
    /// <param name="orderedKeys">行の識別子（初期の並び順）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="orderedKeys"/> が null の場合。</exception>
    public ColorSelectorTabReorderSession(IEnumerable<string> orderedKeys)
    {
        ArgumentNullException.ThrowIfNull(orderedKeys);
        _order = [.. orderedKeys];
    }

    /// <summary>ドラッグ中の行があるかどうかを取得する。</summary>
    /// <value>押下してから確定・取消するまでの間は <see langword="true"/>。</value>
    public bool IsActive => _index >= 0;

    /// <summary>ドラッグが開始された（しきい値を超えた）かどうかを取得する。</summary>
    /// <value>押下後に移動量がしきい値以上になった場合は <see langword="true"/>。</value>
    public bool IsDragging => _isDragging;

    /// <summary>現在の行の並び順を取得する。</summary>
    /// <value>ドラッグ中は移動先へ入れ替えた並び順を含む。</value>
    public IReadOnlyList<string> Order => _order;

    /// <summary>行の押下を記録してドラッグを始める。</summary>
    /// <param name="key">掴んだ行の識別子。</param>
    /// <param name="y">押下した位置（行の並びの中での縦位置・DIP）。</param>
    /// <returns>対象の行が見つかり、押下を記録した場合は <see langword="true"/>。</returns>
    public bool TryBegin(string? key, double y)
    {
        if (key is null)
        {
            return false;
        }

        var index = _order.IndexOf(key);
        if (index < 0)
        {
            return false;
        }

        _index = index;
        _startY = y;
        _isDragging = false;
        _orderBeforeDrag = [.. _order];
        return true;
    }

    /// <summary>ドラッグ中の位置を反映する。</summary>
    /// <param name="y">現在の位置（行の並びの中での縦位置・DIP）。</param>
    /// <param name="rowStride">1 行の高さと行間の合計（DIP。 正の値）。</param>
    /// <returns>開始・移動の結果。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rowStride"/> が 0 以下の場合。</exception>
    public ColorSelectorTabReorderMove Move(double y, double rowStride)
    {
        if (_index < 0)
        {
            return ColorSelectorTabReorderMove.None;
        }

        var started = false;
        if (!_isDragging)
        {
            if (!ColorSelectorLayoutMath.ShouldStartDrag(_startY, y))
            {
                return ColorSelectorTabReorderMove.None;
            }

            _isDragging = true;
            started = true;
        }

        var target = ColorSelectorLayoutMath.ResolveDropIndex(y, rowStride, _order.Count);
        if (target < 0 || target == _index)
        {
            return new ColorSelectorTabReorderMove(started, false, -1, -1);
        }

        var from = _index;
        var movedKey = _order[from];
        _order.RemoveAt(from);
        _order.Insert(target, movedKey);
        _index = target;
        return new ColorSelectorTabReorderMove(started, true, from, target);
    }

    /// <summary>ドラッグを確定する。</summary>
    /// <param name="orderedKeys">確定した行の並び順。 ドラッグが開始されていなかった場合は空。</param>
    /// <returns>並び順を適用すべき（ドラッグが開始されていた）場合は <see langword="true"/>。</returns>
    public bool TryComplete(out IReadOnlyList<string> orderedKeys)
    {
        var moved = _index >= 0 && _isDragging;
        _index = -1;
        _isDragging = false;
        _orderBeforeDrag = null;
        orderedKeys = moved ? [.. _order] : [];
        return moved;
    }

    /// <summary>ドラッグを確定せずに取り消し、開始前の並び順へ戻す（キャプチャを失った場合など）。</summary>
    public void Cancel()
    {
        if (_orderBeforeDrag is { } original)
        {
            _order.Clear();
            _order.AddRange(original);
            _orderBeforeDrag = null;
        }

        _index = -1;
        _isDragging = false;
    }
}
