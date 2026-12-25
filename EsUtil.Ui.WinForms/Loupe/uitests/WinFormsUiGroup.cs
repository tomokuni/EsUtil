using Xunit;

namespace EsUtil.Ui.WinForms.Loupe.Tests;

/// <summary>ルーペの WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsLoupeUi", DisableParallelization = true)]
public sealed class WinFormsLoupeUiGroup;
