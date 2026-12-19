using EsUtil.Ui.WinForms.TextRecognition.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Ui.WinForms.TextRecognition.Tests;

/// <summary><see cref="TextRecognitionLogMessage"/> の出力テスト。</summary>
/// <remarks>本 UI 層の定義は、選択文字をクリップボードへコピーできなかったことの記録だけを持つ。</remarks>
public sealed class TextRecognitionLogMessageTests
{
    /// <summary>既定の接頭辞が規約の値であることを検証する。</summary>
    [Fact]
    internal void DefaultPrefix_規約の接頭辞を持つ()
        => Assert.Equal("[TextRecognition]", TextRecognitionLogMessage.DefaultPrefix);

    /// <summary>コピーの例外が Warning として書式どおりに記録されることを検証する。</summary>
    [Fact]
    internal void LogCopyFailed_コピーの例外を警告として記録する()
    {
        var logger = new RecordingLogger();
        var exception = new InvalidOperationException("クリップボードが使用中です");

        TextRecognitionLogMessage.Prefix = TextRecognitionLogMessage.DefaultPrefix;
        logger.LogCopyFailed(exception);

        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Levels));
        Assert.Equal("[TextRecognition] 選択文字をコピーできませんでした", Assert.Single(logger.Messages));
        Assert.Same(exception, Assert.Single(logger.Exceptions));
    }

    /// <summary>例外を伴わないコピーの失敗が理由付きで Warning として記録されることを検証する。</summary>
    [Fact]
    internal void LogCopyRejected_理由を付けて警告として記録する()
    {
        var logger = new RecordingLogger();

        TextRecognitionLogMessage.Prefix = TextRecognitionLogMessage.DefaultPrefix;
        logger.LogCopyRejected(TextRecognitionLogMessage.ClipboardUnavailableReason);

        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Levels));
        Assert.Equal("[TextRecognition] 選択文字をコピーできませんでした: 理由=クリップボードを利用できません", Assert.Single(logger.Messages));
        Assert.Null(Assert.Single(logger.Exceptions));
    }
}
