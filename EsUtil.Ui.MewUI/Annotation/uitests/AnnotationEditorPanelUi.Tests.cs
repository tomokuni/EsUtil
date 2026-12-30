using Aprillz.MewUI;
using Aprillz.MewUI.Headless;
using EsUtil.Feature.Annotation;
using EsUtil.Platform.Core.Geometry;
using Xunit;

namespace EsUtil.Ui.MewUI.Annotation.Tests;

/// <summary><see cref="AnnotationEditorPanel"/> のウィンドウ表示とパネル実寸の UI 操作テスト。</summary>
[Collection("MewUI")]
public class AnnotationEditorPanelUiTests
{
    private static readonly Lock s_headlessLock = new();
    private static bool s_gdiRegistered;

    private static void EnsureHeadlessBackend()
    {
        lock (s_headlessLock)
        {
            if (s_gdiRegistered)
            {
                return;
            }

            try
            {
                GdiBackend.Register();
                s_gdiRegistered = true;
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already registered", StringComparison.OrdinalIgnoreCase))
            {
                // テスト プロジェクト内ですでに登録済みのバックエンドを再登録せず、同じプロセスの設定を共有する。
                s_gdiRegistered = true;
            }
        }
    }

    [Fact]
    internal void 書式バー_中身の希望寸法までパネルを作れる()
    {
        EnsureHeadlessBackend();

        using var session = HeadlessSession.Start(new HeadlessOptions
        {
            Rendering = HeadlessRendering.MeasureOnly,
            Dpi = 96,
            Clock = HeadlessClock.Virtual,
        });

        var panel = new AnnotationEditorPanel { Width = 400, Height = 300 };
        var size = session.Run(() =>
        {
            using var window = new Window
            {
                WindowSize = WindowSize.Fixed(800, 600),
                Content = panel,
            };
            window.Show();

            panel.CreatePanel(
                AnnotationPanelKind.FormatBar,
                AnnotationPanelAppearance.FormatBar,
                new EsPoint(700, 20));
            var result = panel.GetPanelSize(AnnotationPanelKind.FormatBar);
            panel.RemovePanel(AnnotationPanelKind.FormatBar);
            return result;
        });

        Assert.True(size.Width > 0);
        Assert.True(size.Height > 0);
    }
}
