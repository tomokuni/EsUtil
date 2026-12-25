using Xunit;

namespace EsUtil.Ui.WinForms.Annotation.Tests;

/// <summary>注釈の WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsAnnotationUi", DisableParallelization = true)]
public sealed class WinFormsAnnotationUiGroup;
