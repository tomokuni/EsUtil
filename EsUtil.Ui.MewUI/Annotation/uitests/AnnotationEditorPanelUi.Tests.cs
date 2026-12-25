using Aprillz.MewUI;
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
        var panel = new AnnotationEditorPanel { Width = 400, Height = 300 };
        EsSize size = default;

        using (var window = new Window { WindowSize = WindowSize.Fixed(800, 600), Content = panel })
        {
            Application.Run(window, _ =>
            {
                window.Loaded += () =>
                {
                    try
                    {
                        panel.CreatePanel(
                            AnnotationPanelKind.FormatBar,
                            AnnotationPanelAppearance.FormatBar,
                            new EsPoint(700, 20));
                        size = panel.GetPanelSize(AnnotationPanelKind.FormatBar);
                    }
                    finally
                    {
                        panel.RemovePanel(AnnotationPanelKind.FormatBar);
                        window.Close();
                    }
                };
            });
        }

        Assert.True(size.Width > 0);
        Assert.True(size.Height > 0);
    }
}
