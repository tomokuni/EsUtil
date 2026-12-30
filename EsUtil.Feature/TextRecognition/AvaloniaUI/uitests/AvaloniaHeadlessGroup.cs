using Xunit;

namespace EsUtil.Feature.TextRecognition.AvaloniaUI.Tests;

/// <summary>Avalonia ヘッドレステストの直列化用コレクション定義。</summary>
/// <remarks>
/// Avalonia ヘッドレス（<c>[Fact]</c>）は並列実行非対応（Dispatcher.UIThread が共有）のため、
/// このコレクションに属するテストクラスは直列実行される。<br/>
/// 純粋ロジックのテスト（<c>[Fact]</c>）はコレクションに属さず並列実行される。
/// </remarks>
[CollectionDefinition("AvaloniaHeadless", DisableParallelization = true)]
public sealed class AvaloniaHeadlessGroup;
