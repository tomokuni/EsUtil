using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinForms.SampleKit;
using EsUtil.Ui.WinForms.Thumbnail.Sample.Imaging;
using EsUtil.Ui.WinForms.Thumbnail.Sample.Presentation;
using Microsoft.Extensions.Logging;

namespace EsUtil.Ui.WinForms.Thumbnail.Sample.Views;

/// <summary>サムネイル一覧の動作確認フォーム。</summary>
/// <remarks>
/// <b>確認できること</b>: 折り返し配置・可視範囲・選択の強調（帯と太字）・暗色テーマ・末尾へのスクロール。<br/>
/// 画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: 一覧 / 右下: ログ）を使う。
/// </remarks>
internal static class MainForm
{
    /// <summary>メイン フォームを生成する。</summary>
    /// <returns>生成したフォーム。</returns>
    public static Form Create()
    {
        // ── ログ（Serilog。 非同期に表示する） ──
        var logging = new SampleLogging();
        var logger = logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        var images = new List<EsBitmap>();
        var appearance = ThumbnailAppearance.Default;
        var count = 0;

        var status = new Label { AutoSize = true, Text = "サムネイルを選択してください。" };
        var thumbnails = new ThumbnailControl
        {
            Dock = DockStyle.Fill,
            ImageWidth = 160,
            Logger = logger,
            LogPrefix = "[Thumbnail]",
        };

        // 選択は利用者の操作でコントロール側が変えるため、設定パネルの表示を追随させる
        var selectionRow = SampleSettings.NumberRow(
            "選択インデックス", -1, -1, 10000, 0, value => thumbnails.SelectedIndex = (int)value);

        thumbnails.SelectionChanged += (_, _) =>
        {
            selectionRow.SetValue(thumbnails.SelectedIndex);
            status.Text = $"選択: {thumbnails.SelectedIndex}（{thumbnails.ItemCount} 件中）";
        };
        thumbnails.ItemActivated += (_, e) => status.Text = $"確定: {e.Index}";

        // ── プロパティ設定（対象コントロールの公開プロパティ。 並びは他 UI と共通） ──
        var properties = Column(
            SampleSettings.Number("画像の幅", 160, 40, 400, 0, value => thumbnails.ImageWidth = value),
            selectionRow.Element,
            SampleSettings.Slider("行間", 8, 0, 32, 1, true, value => thumbnails.Options = thumbnails.Options with { RowSpace = value }),
            SampleSettings.Slider("列間", 8, 0, 32, 1, true, value => thumbnails.Options = thumbnails.Options with { ColumnSpace = value }),
            SampleSettings.Slider("内容の余白", 2, 0, 24, 1, true, value => thumbnails.Options = thumbnails.Options with { ContentPadding = value }),
            SampleSettings.Slider("ラベルの左右の余白", 1, 0, 24, 1, true, value => thumbnails.Options = thumbnails.Options with { LabelHorizontalPadding = value }),
            SampleSettings.Slider("画像の最小幅", 16, 16, 320, 8, true, value => thumbnails.Options = thumbnails.Options with { MinimumImageWidth = value }),
            SampleSettings.Slider("最大の列数", 0, 0, 16, 1, true, value => thumbnails.Options = thumbnails.Options with { MaximumColumns = (int)value }),
            SampleSettings.Slider("ラベルの文字サイズ", 11, 6, 24, 1, true, value => Apply(appearance with { LabelFontSize = value })),
            SampleSettings.Slider("ラベルの上下の余白", 1, 0, 16, 1, true, value => Apply(appearance with { LabelVerticalPadding = value })),
            SampleSettings.Check("選択項目（クリックした項目）のラベルを太字にする", true, value => Apply(appearance with { IsSelectedLabelBold = value })),
            SampleSettings.Check("ホバーの背景を表示", true, value => Apply(appearance with { ShowHoverBackground = value })),
            SampleSettings.Check("選択の背景を表示", true, value => Apply(appearance with { ShowSelectionBackground = value })),
            SampleSettings.Check("影の表示", true, value => Apply(appearance with { ShowShadow = value })),
            SampleSettings.Check("暗色テーマ（WinForms はテーマを持たないため個別に指定）", false, value =>
            {
                thumbnails.IsDarkTheme = value;
                thumbnails.RefreshLayout();
            }),
            SampleSettings.Text("ログ接頭辞", "[Thumbnail]", value => thumbnails.LogPrefix = value),
            SampleSettings.Check("描画計画を差し替える（ホバーも選択の帯）", false, value =>
                thumbnails.DrawPlanResolver = value ? static plan => GuideThumbnailPlan.Resolve(in plan) : null));

        // ── API操作（対象コントロールのメソッド実行） ──
        var methods = Column(
            SampleSettings.Buttons(
                ("追加", () => AddItem()),
                ("12 件に戻す", ResetItems),
                ("末尾へスクロール", () => thumbnails.ScrollToIndex(thumbnails.ItemCount - 1))),
            SampleSettings.Buttons(
                ("先頭の説明を変える", () => thumbnails.SetCaption(0, $"長い説明を設定しました {DateTime.Now:HH:mm:ss} これは省略表示を確かめるためのとても長い名前です")),
                ("先頭の画像を差し替える", () => thumbnails.SetImage(0, EsReadOnlyBitmap.FromBitmap(images[0]))),
                ("先頭の画像を消す（SetImage(null)）", () => thumbnails.SetImage(0, null)),
                ("0 件にする（ClearItems）", ClearAll),
                ("解決し直す（RefreshLayout）", () => thumbnails.RefreshLayout()),
                ("先頭の矩形を状態へ（GetSlotBounds）", ShowGetSlotBounds),
                ("可視範囲を状態へ（VisibleRange）", ShowVisibleRange),
                ("提示層の状態を出す（Presentation）", ShowPresentation),
                ("暗色テーマか（IsDarkTheme）", () => status.Text = $"暗色テーマ: {thumbnails.IsDarkTheme}")));

        // 項目の外枠の矩形を状態へ出す（GetSlotBounds の公開 API）
        void ShowGetSlotBounds()
        {
            var bounds = thumbnails.GetSlotBounds(0);
            status.Text = $"先頭の矩形: x={bounds.X:0.#} y={bounds.Y:0.#} w={bounds.Width:0.#} h={bounds.Height:0.#}";
        }

        // 見えている項目の範囲を状態へ出す（VisibleRange の公開 API）
        void ShowVisibleRange()
        {
            var range = thumbnails.VisibleRange;
            status.Text = $"可視範囲: {range.First}〜{range.Last}（{range.Count} 件 / 全 {thumbnails.ItemCount} 件）";
        }

        // 提示層（設定・外観）の状態を出す（Presentation の公開 API）
        void ShowPresentation() =>
            status.Text =
                $"提示層: 行間={thumbnails.Presentation.Options.RowSpace:0.#} " +
                $"ラベルの文字サイズ={thumbnails.Presentation.Appearance.LabelFontSize:0.#} " +
                $"選択の背景={thumbnails.Presentation.Appearance.ShowSelectionBackground}";

        // ── サンプル設定（サンプルアプリの外観と状態） ──
        var samples = Column(
            SampleSettings.LogLevel(logging),
            status,
            SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))));

        for (var i = 0; i < 12; i++)
        {
            AddItem();
        }

        thumbnails.SelectedIndex = 0;

        var log = new SampleLogPanel(logging.Buffer);
        var form = SampleShell.Create("Thumbnail サンプル (WinForms)", properties, methods, samples, thumbnails, log);
        form.FormClosed += (_, _) =>
        {
            foreach (var image in images)
            {
                image.Dispose();
            }

            logging.Dispose();
        };

        return form;

        // 12 件に戻す
        void ResetItems()
        {
            thumbnails.ClearItems();
            foreach (var image in images)
            {
                image.Dispose();
            }

            images.Clear();
            count = 0;
            for (var i = 0; i < 12; i++)
            {
                AddItem();
            }

            thumbnails.SelectedIndex = 0;
        }

        // 画像を 1 件生成して一覧へ追加する
        void AddItem()
        {
            var image = TestImageFactory.Create(320, 200, count);
            image.SetReadOnly();
            images.Add(image);

            var index = thumbnails.Add(EsReadOnlyBitmap.FromBitmap(images[^1]), $"capture-{count:D4}.png", $"生成した画像 {count}", $"item-{count:D4}");

            count++;
            status.Text = $"追加: 添字={index}（{count} 件）";
        }

        // すべての項目を消す（0 件の描画を確かめる）
        void ClearAll()
        {
            thumbnails.ClearItems();
            status.Text = $"0 件にした（項目数={thumbnails.ItemCount}）";
        }

        // 外観を更新してコントロールへ反映する
        void Apply(ThumbnailAppearance value)
        {
            appearance = value;
            thumbnails.Appearance = value;
            thumbnails.RefreshLayout();
        }
    }

    /// <summary>設定の行を縦に並べる。</summary>
    /// <param name="rows">行。</param>
    /// <returns>縦に並べた要素。</returns>
    private static Control Column(params Control[] rows)
    {
        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        panel.Controls.AddRange(rows);
        return panel;
    }
}
