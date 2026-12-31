using Xunit;
using EsUtil.Feature.ColumnPacking.WinUI3.Internal;

namespace EsUtil.Feature.ColumnPacking.WinUI3.Tests;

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

    /// <summary>配置パネルの公開設定と項目供給の入口を検証する。</summary>
    [Fact]
    internal void 公開API_配置と項目供給の入口を持つ()
    {
        var type = typeof(ColumnPackingPanel);

        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.RowSpace)));
        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.ColumnSpace)));
        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.ColumnLimit)));
        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.Algorithm)));
        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.LayoutColumnCount)));
        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.LayoutUsedWidth)));
        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.LayoutMinHeight)));
        Assert.NotNull(type.GetMethod(nameof(ColumnPackingPanel.SetItems)));
        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.ItemsSource)));
        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.ItemTemplate)));
        Assert.NotNull(type.GetProperty(nameof(ColumnPackingPanel.IsItemsSourceFirst)));
    }

    /// <summary>項目の寸法から列数と最小高さを解決し、列数の上限を守ることを検証する。</summary>
    [Fact]
    internal void ColumnPackingCore_列数の上限を守る()
    {
        var core = new EsUtil.Feature.ColumnPacking.ColumnPackingCore();
        var items = new (double Width, double Height)[]
        {
            (100, 40),
            (100, 40),
            (100, 40),
            (100, 40),
        };

        var result = core.Solve(
            items,
            250,
            8,
            8,
            2,
            EsUtil.Feature.ColumnPacking.ColumnPackingAlgorithm.BinarySearch);

        Assert.Equal(2, result.ColumnCount);
        Assert.Equal(4, result.ItemY.Count);
        Assert.True(result.MinHeight > 0);
    }
}
