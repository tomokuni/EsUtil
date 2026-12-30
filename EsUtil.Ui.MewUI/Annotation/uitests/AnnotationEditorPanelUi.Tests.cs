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
    [Fact]
    internal void 書式バー_中身の希望寸法までパネルを作れる()
    {
        GdiBackend.Register();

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
