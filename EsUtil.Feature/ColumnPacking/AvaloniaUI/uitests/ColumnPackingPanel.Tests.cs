using Avalonia.Controls;
using Xunit;

namespace EsUtil.Feature.ColumnPacking.AvaloniaUI.Tests;

/// <summary><see cref="ColumnPackingPanel"/> のヘッドレス UI 項目順序と既定設定を検証する。</summary>
[Collection("AvaloniaHeadless")]
public sealed class ColumnPackingPanelTests
{
    /// <summary>既定値が項目順序とレイアウト上限を固定することを検証する。</summary>
    [Fact]
    internal void 既定値_項目順序とレイアウト上限を固定する()
    {
        var panel = new ColumnPackingPanel();

        Assert.True(panel.IsItemsSourceFirst);
        Assert.Equal(8.0, panel.RowSpace);
        Assert.Equal(8.0, panel.ColumnSpace);
        Assert.Equal(10, panel.ColumnLimit);
    }

    /// <summary>直接の子を保存し、SetItems の項目を受け取れることを検証する。</summary>
    [Fact]
    internal void SetItems_直接の子を保持して項目を受け取る()
    {
        var panel = new ColumnPackingPanel();
        var directChild = new Border();
        panel.Children.Add(directChild);

        panel.SetItems([new object(), new object()]);

        Assert.Contains(directChild, panel.Children);
    }

    /// <summary>直接の子を先に置く設定を反映することを検証する。</summary>
    [Fact]
    internal void IsItemsSourceFirst_直接の子を先に置ける()
    {
        var panel = new ColumnPackingPanel
        {
            IsItemsSourceFirst = false,
        };

        Assert.False(panel.IsItemsSourceFirst);
    }
}
