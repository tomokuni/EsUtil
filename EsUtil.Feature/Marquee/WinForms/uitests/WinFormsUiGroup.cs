using Xunit;

namespace EsUtil.Feature.Marquee.WinForms.Tests;

/// <summary>マーキーの WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsMarqueeUi", DisableParallelization = true)]
public sealed class WinFormsMarqueeUiGroup;
