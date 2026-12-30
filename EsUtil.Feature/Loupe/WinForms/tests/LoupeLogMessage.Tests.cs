using EsUtil.Platform.Core.Imaging;
using EsUtil.Feature.Loupe.WinForms.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EsUtil.Feature.Loupe.WinForms.Tests;

/// <summary><see cref="LoupeLogMessage"/> の LoggerMessage 生成コード（IsEnabled 両パス）を検証するテスト。</summary>
/// <remarks>
/// 拡大元画像（<see cref="LoupeControl.Source"/>）はコントロール固有の概念であり、その変更と描画の例外は<br/>
/// 画像を所有する本 UI が記録する（<see cref="RecordingLogger"/>（IsEnabled=true）と<br/>
/// <see cref="NullLogger"/>（IsEnabled=false）の両方で全メソッドを呼び、生成コードの両パスを網羅する）。
/// </remarks>
public class LoupeLogMessageTests
{
    /// <summary>実ロガー設定時に全ログメソッドが実行されることを検証する。</summary>
    [Fact]
    internal void 実ロガー設定時に全ログメソッドが実行される()
    {
        var logger = new RecordingLogger();
        InvokeAll(logger);

        Assert.True(logger.IsEnabled(LogLevel.Trace));
        Assert.Equal(2, logger.Messages.Count);
    }

    /// <summary>無効ロガーでも全ログメソッドが安全に実行されることを検証する。</summary>
    [Fact]
    internal void 無効ロガーでも全ログメソッドが安全に実行される()
    {
        // IsEnabled=false（NullLogger）でも生成コードの IsEnabled 分岐（false パス）が実行される
        InvokeAll(NullLogger.Instance);
    }

    /// <summary>出力書式が期待どおりであることを検証する。</summary>
    [Fact]
    internal void 出力書式が期待どおりである()
    {
        var logger = new RecordingLogger();
        InvokeAll(logger);

        Assert.Equal("[Loupe] 設定: Source 8x6 → null", logger.Messages[0]);
        Assert.Equal("[Loupe] 描画の更新で例外が発生", logger.Messages[1]);
    }

    /// <summary>拡大元画像のログが同一インスタンスの再設定では出力されないことを検証する。</summary>
    [Fact]
    internal void 拡大元画像のログは同一インスタンスなら出力しない()
    {
        using var read = CreateReadOnlyBitmap(4, 4);
        var logger = new RecordingLogger();

        logger.LogSourceChanged(read, read);
        logger.LogSourceChanged(null, null);

        Assert.Empty(logger.Messages);
    }

    /// <summary>拡大元画像のログが寸法の等しい別インスタンスへの差し替えを出力することを検証する。</summary>
    [Fact]
    internal void 拡大元画像のログは別インスタンスなら出力する()
    {
        using var oldRead = CreateReadOnlyBitmap(8, 6);
        using var newRead = CreateReadOnlyBitmap(8, 6);
        var logger = new RecordingLogger();

        logger.LogSourceChanged(oldRead, newRead);
        logger.LogSourceChanged(oldRead, null);

        Assert.Equal(2, logger.Messages.Count);
        Assert.Equal("[Loupe] 設定: Source 8x6 → 8x6", logger.Messages[0]);
        Assert.Equal("[Loupe] 設定: Source 8x6 → null", logger.Messages[1]);
    }

    /// <summary>例外ログに例外が渡されることを検証する。</summary>
    [Fact]
    internal void 例外ログは例外を受け取る()
    {
        var logger = new RecordingLogger();

        var exception = new InvalidOperationException("失敗");
        logger.LogUpdateError(exception);

        // メッセージ本体は例外本文を含まない（例外は構造化ログのフィールドとして渡す）
        Assert.Equal("[Loupe] 描画の更新で例外が発生", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Levels));
        Assert.Same(exception, Assert.Single(logger.Exceptions));
    }

    /// <summary>操作の例外ログが操作名と接頭辞を含むことを検証する。</summary>
    [Fact]
    internal void 操作の例外ログは操作名を含む()
    {
        var logger = new RecordingLogger();

        logger.LogOperationError(new InvalidOperationException("失敗"), "SetCoordTransform");

        Assert.Equal("[Loupe] SetCoordTransform で例外が発生", Assert.Single(logger.Messages));
    }

    /// <summary>全ログメソッドを指定ロガーで呼び出す。</summary>
    /// <param name="logger">ロガー。</param>
    private static void InvokeAll(ILogger logger)
    {
        using var read = CreateReadOnlyBitmap(8, 6);

        logger.LogSourceChanged(read, null);
        logger.LogUpdateError(new InvalidOperationException("test"));
    }

    /// <summary>テスト用の読み取り専用の画像を生成する。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <returns>生成した画像（読み取りの面）。 破棄は呼び出し側。</returns>
    private static EsReadOnlyBitmap CreateReadOnlyBitmap(int width, int height)
    {
        var bitmap = EsBitmap.Create(width, height);
        bitmap.SetReadOnly();
        var read = EsReadOnlyBitmap.FromBitmap(bitmap);
        bitmap.Dispose();
        return read;
    }

    /// <summary>描画中に拡大元の画像が破棄されたことは Warning で記録する。</summary>
    [Fact]
    internal void LogSourceDisposed_破棄されたことをWarningで記録する()
    {
        var logger = new RecordingLogger();

        var exception = new ObjectDisposedException("source");
        logger.LogSourceDisposed(exception);

        Assert.Equal("[Loupe] 描画中に拡大元の画像が破棄されたため、画像の層を描きませんでした", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Levels));
        Assert.Same(exception, Assert.Single(logger.Exceptions));
    }


    /// <summary>ジオメトリの実数は自然な表記で記録する。</summary>
    [Fact]
    internal void LogGeometry_実数を自然な表記で記録する()
    {
        var logger = new RecordingLogger();
        var width = 0.1;
        var height = 0.2;

        logger.LogGeometry(width + height, 12.5, 256, 1.25);

        Assert.Equal("[Loupe] ジオメトリ: 表示=0.3x12.5 (DIP) / 画素=256 / 倍率=1.25", Assert.Single(logger.Messages));
    }

}
