using Xunit;

namespace EsUtil.Feature.CropView.WinForms.Tests;

/// <summary>切り出しビューの WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsCropViewUi", DisableParallelization = true)]
public sealed class WinFormsCropViewUiGroup;
