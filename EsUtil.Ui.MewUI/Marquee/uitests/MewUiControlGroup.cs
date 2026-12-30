using Xunit;

namespace EsUtil.Ui.MewUI.Marquee.Tests;

/// <summary>MewUI のオフスクリーン描画とマウスイベント配送を直列化するテスト コレクション。</summary>
[CollectionDefinition("MewUI", DisableParallelization = true)]
public sealed class MewUiControlGroup;
