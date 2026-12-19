using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinForms.Thumbnail.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace EsUtil.Ui.WinForms.Thumbnail.Tests;

/// <summary>サムネイル一覧（WinForms 版）の公開 API とログの単体テスト。</summary>
/// <remarks>
/// コントロールの生成とプロパティ設定・公開メソッドのみを検証するため、ウィンドウ表示を必要としない。<br/>
/// 入力（マウス）はウィンドウを必要とするため、公開 API 経由で検証できる範囲に限定する。<br/>
/// 画像の所有権はコントロールへ移るため、テストからは解放しない（コントロールの破棄で解放される）。
/// </remarks>
[Collection(ThumbnailLogPrefix.Name)]
public class ThumbnailControlTests
{
    /// <summary>指定サイズの画像を生成する。</summary>
    /// <param name="width">幅（ピクセル）。</param>
    /// <param name="height">高さ（ピクセル）。</param>
    /// <returns>生成した画像。 所有権は <see cref="ThumbnailControl"/> へ移す。</returns>
    private static EsReadOnlyBitmap CreateBitmap(int width, int height) => EsReadOnlyBitmap.Create(width, height);

    /// <summary>項目を末尾へ追加し、追加した添字を返すことを検証する。</summary>
    [Fact]
    internal void Add_項目を末尾へ追加する()
    {
        using var control = new ThumbnailControl();

        Assert.Equal(0, control.Add(null, "a"));
        Assert.Equal(1, control.Add(null, "b"));
        Assert.Equal(2, control.ItemCount);
    }

    /// <summary>選択の設定と範囲外の解除を検証する。</summary>
    [Fact]
    internal void SelectedIndex_範囲外は選択を解除する()
    {
        using var control = new ThumbnailControl();
        control.Add(null, "a");
        control.Add(null, "b");
        var raised = 0;
        control.SelectionChanged += (_, _) => raised++;

        control.SelectedIndex = 1;
        Assert.Equal(1, control.SelectedIndex);

        control.SelectedIndex = 5;
        Assert.Equal(-1, control.SelectedIndex);
        Assert.Equal(2, raised);
    }

    /// <summary>一覧を空にすると項目数が 0 になることを検証する。</summary>
    [Fact]
    internal void ClearItems_項目を空にする()
    {
        using var control = new ThumbnailControl();
        control.Add(CreateBitmap(8, 8), "a");
        control.Add(CreateBitmap(8, 8), "b");

        control.ClearItems();

        Assert.Equal(0, control.ItemCount);
    }

    /// <summary>範囲外の添字では何もしないことを検証する。</summary>
    [Fact]
    internal void SetImage_範囲外の添字では何もしない()
    {
        using var control = new ThumbnailControl();
        control.Add(null, "a");

        control.SetImage(-1, null);
        control.SetImage(5, null);
        control.SetCaption(5, "x");

        Assert.Equal(1, control.ItemCount);
    }

    /// <summary>レイアウト後の項目の矩形が内容の座標で返ることを検証する。</summary>
    [Fact]
    internal void GetSlotBounds_レイアウト後に矩形を返す()
    {
        using var control = new ThumbnailControl { Width = 400, Height = 300 };
        control.Add(null, "a");

        control.RefreshLayout();

        var bounds = control.GetSlotBounds(0);
        Assert.True(bounds.Width > 0);
        Assert.True(bounds.Height > 0);
        Assert.True(control.GetSlotBounds(5).IsEmpty);
    }

    /// <summary>項目数の変更がログへ記録されることを検証する。</summary>
    [Fact]
    internal void Add_と_ClearItems_は項目数を記録する()
    {
        var logger = new RecordingLogger();
        var original = ThumbnailLogMessage.Prefix;

        try
        {
            using var control = new ThumbnailControl { Logger = logger, LogPrefix = "[Test]" };
            logger.Messages.Clear();
            logger.Levels.Clear();
            control.Add(null, "a");
            control.Add(null, "b");
            control.ClearItems();
        }
        finally
        {
            ThumbnailLogMessage.Prefix = original;
        }

        Assert.Equal(
            [
                "[Test] 設定: ItemCount 0 → 1",
                "[Test] 設定: ItemCount 1 → 2",
                "[Test] 設定: ItemCount 2 → 0",
            ],
            logger.Messages);
        // 一件ずつの追加は高頻度（読み込みで件数分）のため Trace、一括のクリアは低頻度のため Information
        Assert.Equal([LogLevel.Trace, LogLevel.Trace, LogLevel.Information], logger.Levels);
    }

    /// <summary>暗色テーマの切り替えがテーマ変更として記録されることを検証する。</summary>
    [Fact]
    internal void IsDarkTheme_テーマの切り替えを記録する()
    {
        var logger = new RecordingLogger();
        var original = ThumbnailLogMessage.Prefix;

        try
        {
            using var control = new ThumbnailControl { Logger = logger, LogPrefix = "[Test]" };
            logger.Messages.Clear();
            logger.Levels.Clear();

            control.IsDarkTheme = true;
            control.IsDarkTheme = true;
        }
        finally
        {
            ThumbnailLogMessage.Prefix = original;
        }

        Assert.Equal("[Test] テーマが変わりました: 暗色=True", Assert.Single(logger.Messages));
        Assert.Equal(LogLevel.Debug, Assert.Single(logger.Levels));
    }

    /// <summary>画像の差し替えがログへ記録されることを検証する。</summary>
    [Fact]
    internal void SetImage_画像の差し替えを記録する()
    {
        var logger = new RecordingLogger();
        var original = ThumbnailLogMessage.Prefix;

        try
        {
            using var control = new ThumbnailControl { Logger = logger, LogPrefix = "[Test]" };
            control.Add(null, "a");
            logger.Messages.Clear();

            control.SetImage(0, CreateBitmap(8, 6));
            control.SetImage(0, null);
        }
        finally
        {
            ThumbnailLogMessage.Prefix = original;
        }

        Assert.Equal(
            ["[Test] 設定: Image[0] null → 8x6", "[Test] 設定: Image[0] 8x6 → null"],
            logger.Messages);
    }

    /// <summary>null のロガーを設定しても例外にしないことを検証する。</summary>
    [Fact]
    internal void Log_nullを設定しても例外にしない()
    {
        using var control = new ThumbnailControl { Logger = null! };

        control.Add(null, "a");

        Assert.Equal(1, control.ItemCount);
    }

    /// <summary>クライアント座標（物理ピクセル）を内容の座標（DIP）へ換算することを検証する。</summary>
    /// <remarks>
    /// <b>配置は DIP、マウスは物理ピクセル</b>である: 換算を忘れると高 DPI で押した項目と選ばれる項目がずれる。
    /// </remarks>
    [Fact]
    internal void ToContentDip_DPIの倍率で物理ピクセルをDIPへ換算する()
    {
        using var control = new ThumbnailControl { ClientToPixelScaling = 1.5 };

        var dip = control.ToContentDip(new System.Drawing.Point(240, 150));

        Assert.Equal(160, dip.X, 3);
        Assert.Equal(100, dip.Y, 3);
    }

    /// <summary>スケーリング係数を変えると項目の幅が DIP のまま保たれることを検証する。</summary>
    /// <remarks>画像の幅（DIP）は設定値であり、DPI が変わっても画素の幅だけが変わる。</remarks>
    [Fact]
    internal void ClientToPixelScaling_変えても項目の幅はDIPのまま()
    {
        using var control = new ThumbnailControl { ImageWidth = 100 };
        control.Add(null, "a");
        var before = control.GetSlotBounds(0);

        control.ClientToPixelScaling = 1.5;
        var after = control.GetSlotBounds(0);

        Assert.Equal(before.Width, after.Width, 3);
    }
}
