using Xunit;
using EsUtil.Feature.ColumnPacking.AvaloniaUI.Internal;

namespace EsUtil.Feature.ColumnPacking.AvaloniaUI.Tests;

/// <summary><see cref="DualSourceItemsManager"/> の単体テスト。</summary>
public class DualSourceItemsManagerTests
{
    /// <summary>IsItemsSourceFirst_既定は true</summary>
    [Fact]
    internal void IsItemsSourceFirst_既定はtrue()
        => Assert.True(new DualSourceItemsManager().IsItemsSourceFirst);

    /// <summary>IsItemsSourceFirst_設定を反映する</summary>
    [Fact]
    internal void IsItemsSourceFirst_設定を反映する()
    {
        var manager = new DualSourceItemsManager { IsItemsSourceFirst = false };

        Assert.False(manager.IsItemsSourceFirst);
    }

    /// <summary>HasDirectChildItemsStored_初期状態は false</summary>
    [Fact]
    internal void HasDirectChildItemsStored_初期状態はfalse()
        => Assert.False(new DualSourceItemsManager().HasDirectChildItemsStored);

    /// <summary>DirectChildItems_初期状態は空</summary>
    [Fact]
    internal void DirectChildItems_初期状態は空()
        => Assert.Empty(new DualSourceItemsManager().DirectChildItems);

    /// <summary>Reset_保存の状態を戻す</summary>
    [Fact]
    internal void Reset_保存の状態を戻す()
    {
        var manager = new DualSourceItemsManager();

        manager.Reset();

        Assert.False(manager.HasDirectChildItemsStored);
        Assert.Empty(manager.DirectChildItems);
    }

    /// <summary>GenerateItemsSourceElements_ItemsSourceがnullなら空</summary>
    [Fact]
    internal void GenerateItemsSourceElements_ItemsSourceがnullなら空()
        => Assert.Empty(DualSourceItemsManager.GenerateItemsSourceElements(null, null));

    /// <summary>GenerateItemsSourceElements_ItemTemplateがnullなら空</summary>
    /// <remarks>テンプレートが無い場合は要素を作れないため、例外にせず空を返す。</remarks>
    [Fact]
    internal void GenerateItemsSourceElements_ItemTemplateがnullなら空()
        => Assert.Empty(DualSourceItemsManager.GenerateItemsSourceElements(new object[] { 1, 2, 3 }, null));

    /// <summary>GenerateItemsSourceElements_空のItemsSourceなら空</summary>
    [Fact]
    internal void GenerateItemsSourceElements_空のItemsSourceなら空()
        => Assert.Empty(DualSourceItemsManager.GenerateItemsSourceElements(Array.Empty<object>(), null));

    /// <summary>GenerateElements_項目がnullなら空</summary>
    [Fact]
    internal void GenerateElements_項目がnullなら空()
        => Assert.Empty(DualSourceItemsManager.GenerateElements(null, null));
}
