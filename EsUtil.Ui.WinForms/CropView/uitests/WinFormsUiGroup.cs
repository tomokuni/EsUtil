using Xunit;

namespace EsUtil.Ui.WinForms.CropView.Tests;

/// <summary>切り出しビューの WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsCropViewUi", DisableParallelization = true)]
public sealed class WinFormsCropViewUiGroup;
