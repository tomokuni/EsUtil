using Xunit;

namespace EsUtil.Feature.Thumbnail.WinForms.Tests;

/// <summary>サムネイル一覧の WinForms UI 操作テストを直列で実行するコレクション。</summary>
[CollectionDefinition("WinFormsThumbnailUi", DisableParallelization = true)]
public sealed class WinFormsThumbnailUiGroup;
