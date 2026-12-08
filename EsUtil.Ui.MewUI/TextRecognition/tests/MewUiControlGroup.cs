using Xunit;

namespace EsUtil.Ui.MewUI.TextRecognition.Tests;

/// <summary>MewUI のコントロールを作るテストのコレクション。</summary>
/// <remarks>
/// <b>並列実行しない</b>: MewUI のコントロールは生成のたびに要素の親をたどるため、
/// 同時に生成すると <see cref="NullReferenceException"/> になる（実測 2026-12-08）。
/// </remarks>
[CollectionDefinition("MewUiControl", DisableParallelization = true)]
public sealed class MewUiControlGroup;
