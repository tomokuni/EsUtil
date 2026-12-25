using EsUtil.Platform.Core.Capture;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native;
using EsUtil.Platform.Core.Window;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Capture;

/// <summary><see cref="CaptureOwnerScope"/>の退避順序と復帰を検証する。</summary>
public class CaptureOwnerScopeTests
{
    [Fact]
    internal void Enter_除外に成功した場合は退避を予約する()
    {
        var log = new List<string>();
        var service = new FakeWindowService(log);
        var owner = new FakeOwner(log);

        using (var scope = CaptureOwnerScope.Enter(
            service, EsWindow.FromHandle(1, "HWND"), owner, hideOwner: true))
        {
            Assert.True(scope.IsExcluded);
            Assert.Equal(["exclude:True"], log);

            scope.ApplyPendingHide();
            scope.ApplyPendingHide();
            Assert.Equal(["exclude:True", "hide"], log);
        }

        Assert.Equal(["exclude:True", "hide", "restore", "exclude:False"], log);
    }

    [Fact]
    internal void Enter_除外に失敗した場合は撮影の前に退避する()
    {
        var log = new List<string>();
        var service = new FakeWindowService(log) { CanExclude = false };
        var owner = new FakeOwner(log);

        using (var scope = CaptureOwnerScope.Enter(
            service, EsWindow.FromHandle(1, "HWND"), owner, hideOwner: true))
        {
            Assert.False(scope.IsExcluded);
            Assert.Equal(["exclude:True", "hide"], log);

            scope.ApplyPendingHide();
            Assert.Equal(["exclude:True", "hide"], log);
        }

        Assert.Equal(["exclude:True", "hide", "restore"], log);
    }

    [Fact]
    internal void Enter_設定が偽の場合は退避しない()
    {
        var log = new List<string>();
        var service = new FakeWindowService(log);
        var owner = new FakeOwner(log);

        using (CaptureOwnerScope.Enter(
            service, EsWindow.FromHandle(1, "HWND"), owner, hideOwner: false))
        {
            Assert.Empty(log);
        }

        Assert.Empty(log);
    }

    [Fact]
    internal void Enter_オーナーが非表示の場合は退避しない()
    {
        var log = new List<string>();
        var service = new FakeWindowService(log);
        var owner = new FakeOwner(log) { IsVisible = false };

        using (CaptureOwnerScope.Enter(
            service, EsWindow.FromHandle(1, "HWND"), owner, hideOwner: true))
        {
            Assert.Empty(log);
        }

        Assert.Empty(log);
    }

    [Fact]
    internal void Dispose_二重に呼んでも復帰は1回だけ()
    {
        var log = new List<string>();
        var service = new FakeWindowService(log);
        var owner = new FakeOwner(log);

        var scope = CaptureOwnerScope.Enter(
            service, EsWindow.FromHandle(1, "HWND"), owner, hideOwner: true);
        scope.ApplyPendingHide();
        scope.Dispose();
        scope.Dispose();

        Assert.Equal(["exclude:True", "hide", "restore", "exclude:False"], log);
    }

    [Fact]
    internal void Dispose_破棄後は予約した退避を実行しない()
    {
        var log = new List<string>();
        var service = new FakeWindowService(log);
        var owner = new FakeOwner(log);

        var scope = CaptureOwnerScope.Enter(
            service, EsWindow.FromHandle(1, "HWND"), owner, hideOwner: true);
        scope.Dispose();
        scope.ApplyPendingHide();

        Assert.Equal(["exclude:True", "restore", "exclude:False"], log);
    }

    private sealed class FakeWindowService(List<string> log) : IWindowService
    {
        public bool CanExclude { get; init; } = true;

        public void HideFromTaskSwitcher(EsPlatformHandle handle) => log.Add("task-switcher");

        public bool TrySetCaptureExclusion(EsPlatformHandle handle, bool exclude)
        {
            log.Add($"exclude:{exclude}");
            return CanExclude;
        }

        public void SetBounds(EsPlatformHandle handle, EsRectInt bounds) => log.Add("bounds");
        public void CloseWindowForRecovery(EsPlatformHandle handle) => log.Add("close-recovery");

        public bool TryClientToScreen(
            EsPlatformHandle handle, EsPointInt clientPoint, out EsPointInt screenPoint)
        {
            screenPoint = clientPoint;
            return true;
        }

        public bool TryScreenToClient(
            EsPlatformHandle handle, EsPointInt screenPoint, out EsPointInt clientPoint)
        {
            clientPoint = screenPoint;
            return true;
        }
    }

    private sealed class FakeOwner(List<string> log) : ICaptureOwnerWindow
    {
        public bool IsVisible { get; init; } = true;
        public void HideOffScreen() => log.Add("hide");
        public void RestorePlacement() => log.Add("restore");
    }
}
