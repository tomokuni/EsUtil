using Xunit;
using EsUtil.Feature.TextRecognition.Core.Internal;

namespace EsUtil.Feature.TextRecognition.Engines.Tests;

/// <summary><see cref="TextRecognizerFactory"/> の検証（OS の照会を伴わない範囲）。</summary>
public sealed class TextRecognizerFactoryTests
{
    /// <summary>既定の指定が自動であることを確認する。</summary>
    [Fact]
    internal void Default_engine_is_auto()
    {
        var factory = new TextRecognizerFactory();

        Assert.Equal(TextRecognitionEngine.Auto, factory.Engine);
    }

    /// <summary>一覧に無い値は自動へ戻すことを確認する。</summary>
    [Fact]
    internal void Unknown_engine_falls_back_to_auto()
    {
        var factory = new TextRecognizerFactory { Engine = (TextRecognitionEngine)999 };

        Assert.Equal(TextRecognitionEngine.Auto, factory.Engine);
    }

    /// <summary>指定したエンジンを保持することを確認する。</summary>
    [Fact]
    internal void Engine_is_kept()
    {
        var factory = new TextRecognizerFactory { Engine = TextRecognitionEngine.WindowsOcr };

        Assert.Equal(TextRecognitionEngine.WindowsOcr, factory.Engine);
    }

    /// <summary>RapidOCR の取得先が利用者のデータ配下であることを確認する。</summary>
    [Fact]
    internal void RapidOcr_root_is_under_local_app_data()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.StartsWith(localAppData, TextRecognizerFactory.RapidOcrRoot, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(Path.Combine("EsUtil", "ocr", "rapidocr"), TextRecognizerFactory.RapidOcrRoot, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>エンジンの生成が契約（<see cref="ITextRecognizerFactory"/>）を満たすことを確認する。</summary>
    [Fact]
    internal void Implements_factory_contract()
    {
        Assert.IsAssignableFrom<ITextRecognizerFactory>(new TextRecognizerFactory());
    }

    /// <summary>指定したエンジンでも、使えないときに次のエンジンへ進める並びを返すことを確認する。</summary>
    [Fact]
    internal void Create_returns_chain_starting_with_specified_engine()
    {
        var factory = new TextRecognizerFactory { Engine = TextRecognitionEngine.WindowsOcr };

        var engine = Assert.IsType<OcrEngineChain>(factory.Create());

        Assert.Equal("windows-ocr", engine.Engines[0].EngineId);
        Assert.Equal(TextRecognitionEngines.FallbackOrder.Count, engine.Engines.Count);
    }

    /// <summary>同じ指定の間は同じ実装を返し、利用できないエンジンの記録を失わないことを確認する。</summary>
    [Fact]
    internal void Create_reuses_chain_for_same_selection()
    {
        var factory = new TextRecognizerFactory();

        Assert.Same(factory.Create(), factory.Create());
    }
}
