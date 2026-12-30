using Xunit;

namespace EsUtil.Ui.MewUI.TextRecognition.Tests;

/// <summary>MewUI のコントロールを作るテストのコレクション。</summary>
/// <remarks>
/// 並列実行しない。MewUI のコントロールは要素の親をたどる処理がスレッド セーフでない。
/// </remarks>
[CollectionDefinition("MewUiControl", DisableParallelization = true)]
public sealed class MewUiControlGroup;