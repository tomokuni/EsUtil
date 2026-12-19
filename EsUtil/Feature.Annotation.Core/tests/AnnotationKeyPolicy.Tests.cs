using EsUtil.Feature.Annotation.Core.Interaction;
using EsUtil.Platform.Core.Input;
using Xunit;

namespace EsUtil.Feature.Annotation.Core.Tests;

/// <summary><see cref="AnnotationKeyPolicy"/> の仕様テスト（キーの割り当て）。</summary>
public class AnnotationKeyPolicyTests
{
    /// <summary>修飾キーとキーに応じたコマンドへ解決することを検証する。</summary>
    /// <param name="key">押されたキー。</param>
    /// <param name="control">Ctrl キーが押されているかどうか。</param>
    /// <param name="hasBubble">吹き出しを選んでいるかどうか。</param>
    /// <param name="expected">期待するコマンド。</param>
    [Theory]
    [InlineData(EsKey.Z, true, false, AnnotationKeyCommand.Undo)]
    [InlineData(EsKey.Y, true, false, AnnotationKeyCommand.Redo)]
    [InlineData(EsKey.Z, false, false, AnnotationKeyCommand.None)]
    [InlineData(EsKey.Delete, false, false, AnnotationKeyCommand.Delete)]
    [InlineData(EsKey.Enter, false, true, AnnotationKeyCommand.BeginEdit)]
    [InlineData(EsKey.Enter, false, false, AnnotationKeyCommand.None)]
    [InlineData(EsKey.Left, false, false, AnnotationKeyCommand.Nudge)]
    [InlineData(EsKey.Down, false, false, AnnotationKeyCommand.Nudge)]
    [InlineData(EsKey.A, false, false, AnnotationKeyCommand.None)]
    internal void キーと修飾キーからコマンドを解決する(EsKey key, bool control, bool hasBubble, AnnotationKeyCommand expected)
        => Assert.Equal(expected, AnnotationKeyPolicy.Resolve(key, control, false, hasBubble));

    /// <summary>本文の編集中はどのキーも処理しないことを検証する。</summary>
    /// <param name="key">押されたキー。</param>
    /// <param name="control">Ctrl キーが押されているかどうか。</param>
    [Theory]
    [InlineData(EsKey.Z, true)]
    [InlineData(EsKey.Delete, false)]
    [InlineData(EsKey.Enter, false)]
    [InlineData(EsKey.Left, false)]
    internal void 本文の編集中は処理しない(EsKey key, bool control)
        => Assert.Equal(AnnotationKeyCommand.None, AnnotationKeyPolicy.Resolve(key, control, true, true));
}
