using Xunit;

namespace EsUtil.Ui.WinForms.TextRecognition.Tests;

/// <summary>文字認識の WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsTextRecognitionUi", DisableParallelization = true)]
public sealed class WinFormsTextRecognitionUiGroup;
