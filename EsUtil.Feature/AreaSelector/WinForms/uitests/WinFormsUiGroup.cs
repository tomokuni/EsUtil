using Xunit;

namespace EsUtil.Feature.AreaSelector.WinForms.Tests;

/// <summary>領域選択の WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsAreaSelectorUi", DisableParallelization = true)]
public sealed class WinFormsAreaSelectorUiGroup;
