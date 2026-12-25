using Xunit;

namespace EsUtil.Ui.WinForms.Marquee.Tests;

/// <summary>マーキーの WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsMarqueeUi", DisableParallelization = true)]
public sealed class WinFormsMarqueeUiGroup;
