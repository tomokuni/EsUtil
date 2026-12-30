using Xunit;

namespace EsUtil.Feature.Loupe.WinForms.Tests;

/// <summary>ルーペの WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsLoupeUi", DisableParallelization = true)]
public sealed class WinFormsLoupeUiGroup;
