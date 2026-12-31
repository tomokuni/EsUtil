using Aprillz.MewUI.Controls;
using Xunit;
using EsUtil.Feature.ColumnPacking.MewUI.Internal;

namespace EsUtil.Feature.ColumnPacking.MewUI.Tests;

/// <summary><see cref="DualSourceItemsManager"/> の単体テスト。</summary>
[Collection("MewUI")]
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
        => Assert.Empty(new DualSourceItemsManager().GenerateItemsSourceElements(null, null));

    /// <summary>GenerateItemsSourceElements_ItemTemplateがnullなら空</summary>
    /// <remarks>テンプレートが無い場合は要素を作れないため、例外にせず空を返す。</remarks>
    [Fact]
    internal void GenerateItemsSourceElements_ItemTemplateがnullなら空()
        => Assert.Empty(new DualSourceItemsManager().GenerateItemsSourceElements(new object[] { 1, 2, 3 }, null));

    /// <summary>GenerateItemsSourceElements_空のItemsSourceなら空</summary>
    [Fact]
    internal void GenerateItemsSourceElements_空のItemsSourceなら空()
        => Assert.Empty(new DualSourceItemsManager().GenerateItemsSourceElements(Array.Empty<object>(), null));

    /// <summary>GenerateElements_項目がnullなら空</summary>
    [Fact]
    internal void GenerateElements_項目がnullなら空()
        => Assert.Empty(new DualSourceItemsManager().GenerateElements(null, null));

    /// <summary>直接の子を保存した後に別の呼び出しで上書きしない。</summary>
    [Fact]
    internal void SaveDirectChildItems_最初の内容だけを保存する()
    {
        var manager = new DualSourceItemsManager();
        var first = new Grid();
        var second = new Grid();

        manager.SaveDirectChildItems([first]);
        manager.SaveDirectChildItems([second]);

        var direct = Assert.Single(manager.DirectChildItems);
        Assert.Same(first, direct);
    }

    /// <summary>ItemsSource を先に置く既定順序を固定する。</summary>
    [Fact]
    internal void RebuildChildren_ItemsSourceFirstがtrueならデータ要素を先に置く()
    {
        var manager = new DualSourceItemsManager();
        var direct = new Grid();
        var data = new Grid();
        var target = new Grid();

        manager.SaveDirectChildItems([direct]);
        manager.RebuildChildren(target, [data]);

        Assert.Equal(2, target.Count);
        Assert.Same(data, target[0]);
        Assert.Same(direct, target[1]);
    }

    /// <summary>直接の子を先に置く設定を固定する。</summary>
    [Fact]
    internal void RebuildChildren_ItemsSourceFirstがfalseなら直接の子を先に置く()
    {
        var manager = new DualSourceItemsManager { IsItemsSourceFirst = false };
        var direct = new Grid();
        var data = new Grid();
        var target = new Grid();

        manager.SaveDirectChildItems([direct]);
        manager.RebuildChildren(target, [data]);

        Assert.Equal(2, target.Count);
        Assert.Same(direct, target[0]);
        Assert.Same(data, target[1]);
    }
}
