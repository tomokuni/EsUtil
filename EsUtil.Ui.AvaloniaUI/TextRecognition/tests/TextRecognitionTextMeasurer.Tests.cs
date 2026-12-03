using Avalonia.Headless.XUnit;
using Xunit;

namespace EsUtil.Ui.AvaloniaUI.TextRecognition.Tests;

/// <summary>重ねて描く文字の実測（<see cref="TextRecognitionOverlayControl.Measure"/>）の検証。</summary>
/// <remarks>
/// <b>文字の境界が文字数ぶん返る</b>ことを確かめる（選択の矩形と押した位置の判定がこの位置だけを使うため、
/// 数が足りないと選択が行の端へ張り付く）。
/// </remarks>
public sealed class TextRecognitionTextMeasurerTests
{
    /// <summary>文字の境界が文字数 + 1 個返り、右へ単調に進むことを確認する。</summary>
    [AvaloniaFact]
    internal void Measure_returns_monotonic_offsets()
    {
        var overlay = new TextRecognitionOverlayControl();
        const string text = "abcあい";

        var metrics = overlay.Measure(text, 20);

        Assert.Equal(text.Length, metrics.Length);
        Assert.Equal(0, metrics.ResolveOffset(0), 3);
        Assert.True(metrics.Size.Height > 0, $"height={metrics.Size.Height}");
        Assert.False(metrics.Offsets.IsDefault);
        for (var i = 0; i < metrics.Length; i++)
        {
            Assert.True(
                metrics.ResolveOffset(i + 1) >= metrics.ResolveOffset(i),
                $"offset[{i}]={metrics.ResolveOffset(i)} offset[{i + 1}]={metrics.ResolveOffset(i + 1)}");
        }

        // 末尾は文字列の幅の近く（字の送りだけを持つため、実寸の幅とほぼ一致する）
        Assert.True(metrics.ResolveOffset(metrics.Length) > 0);
        Assert.True(
            Math.Abs(metrics.Size.Width - metrics.ResolveOffset(metrics.Length)) <= 2,
            $"width={metrics.Size.Width} end={metrics.ResolveOffset(metrics.Length)}");
    }

    /// <summary>空の文字列は空の実測になることを確認する。</summary>
    [AvaloniaFact]
    internal void Measure_returns_empty_for_empty_text()
        => Assert.Equal(0, new TextRecognitionOverlayControl().Measure("", 20).Length);
}
