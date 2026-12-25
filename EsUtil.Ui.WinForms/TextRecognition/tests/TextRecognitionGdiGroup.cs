using Xunit;

namespace EsUtil.Ui.WinForms.TextRecognition.Tests;

/// <summary>GDI+ の共有面を使う文字認識テストを直列で実行するコレクション。</summary>
[CollectionDefinition("TextRecognitionGdi", DisableParallelization = true)]
public sealed class TextRecognitionGdiGroup;
