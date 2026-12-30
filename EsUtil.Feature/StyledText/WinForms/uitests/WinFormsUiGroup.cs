using Xunit;

namespace EsUtil.Feature.StyledText.WinForms.Tests;

/// <summary>本文編集の WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsStyledTextUi", DisableParallelization = true)]
public sealed class WinFormsStyledTextUiGroup;
