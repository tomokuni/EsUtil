using Xunit;

namespace EsUtil.Ui.MewUI.SelectionOverlay.Tests;

/// <summary>MewUI の要素を生成するテストを直列化するグループ。</summary>
/// <remarks>MewUI のビジュアル ツリーはスレッドセーフではないため、要素を生成するテストは並列実行しない。</remarks>
[CollectionDefinition("MewUiControl", DisableParallelization = true)]
public sealed class MewUiControlGroup;