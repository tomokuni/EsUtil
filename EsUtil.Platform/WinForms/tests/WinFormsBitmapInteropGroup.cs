using Xunit;

namespace EsUtil.Platform.WinForms.Tests;

/// <summary>GDI+ 共有ビットマップの静的カウンターを直列で検証するコレクション。</summary>
[CollectionDefinition("WinFormsBitmapInterop", DisableParallelization = true)]
public sealed class WinFormsBitmapInteropGroup;
