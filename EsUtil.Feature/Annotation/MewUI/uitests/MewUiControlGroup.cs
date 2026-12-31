using Xunit;

namespace EsUtil.Feature.Annotation.MewUI.Tests;

/// <summary>MewUI のウィンドウと描画コンテキストを使うテストを直列化するグループ。</summary>
[CollectionDefinition("MewUI", DisableParallelization = true)]
public sealed class MewUiControlGroup;
