using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.WinUI3.Imaging;
using EsUtil.Platform.WinUI3.Drawing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace EsUtil.Feature.Thumbnail.WinUI3;

/// <summary>サムネイル一覧の 1 件分の単純な XAML 要素。</summary>
internal sealed partial class ThumbnailTile : Canvas
{
    /// <summary>選択・ホバーの強調帯。</summary>
    private readonly Border _background = new()
    {
        IsHitTestVisible = false,
        CornerRadius = new CornerRadius(4),
    };

    /// <summary>影（グラデーションではなく半透明の矩形）。</summary>
    private readonly Border _shadow = new()
    {
        IsHitTestVisible = false,
        BorderThickness = new Thickness(0),
        Background = new SolidColorBrush(Windows.UI.Color.FromArgb(64, 0, 0, 0)),
        CornerRadius = new CornerRadius(4),
    };

    /// <summary>項目の画像。</summary>
    private readonly Image _image = new()
    {
        IsHitTestVisible = false,
        Stretch = Stretch.Fill,
    };

    /// <summary>項目の名前。</summary>
    private readonly TextBlock _label = new()
    {
        IsHitTestVisible = false,
    };

    /// <summary>表示用画像の変換キャッシュ。</summary>
    private EsReadOnlyBitmapCache? _cache;

    /// <summary>最後に適用した描画計画。</summary>
    private ThumbnailDrawPlan? _plan;

    /// <summary>利用者が渡したツールヒント本文。</summary>
    private string? _toolTip;

    /// <summary>表示する画像。</summary>
    private EsReadOnlyBitmap? _source;

    /// <summary>サムネイル 1 件分の要素を生成する。</summary>
    public ThumbnailTile(EsReadOnlyBitmap? image, string caption, string? toolTip, object? tag)
    {
        Tag = tag;
        Caption = caption;
        _toolTip = toolTip;

        Children.Add(_shadow);
        Children.Add(_background);
        Children.Add(_image);
        Children.Add(_label);

        SetImage(image);
        SetCaption(caption);
        PointerEntered += (_, _) => UpdateToolTip();
    }

    /// <summary>表示する名前を取得する。</summary>
    public string Caption { get; private set; }

    /// <summary>表示する画像を取得する。</summary>
    public EsReadOnlyBitmap? Source => _source;

    /// <summary>名前の前景ブラシを取得する。</summary>
    public Brush? LabelForeground => _label.Foreground;

    /// <summary>表示する画像を設定する。</summary>
    public void SetImage(EsReadOnlyBitmap? image)
    {
        _source = image;
        ApplyVisual();
        InvalidateMeasure();
    }

    /// <summary>表示する名前を設定する。</summary>
    public void SetCaption(string caption)
    {
        Caption = caption;
        _label.Text = caption;
        if (XamlRoot is not null)
        {
            UpdateToolTip();
        }
        InvalidateMeasure();
    }

    /// <summary>プールされた要素へ項目の内容を差し替える。</summary>
    public void SetContent(EsReadOnlyBitmap? image, string caption, string? toolTip, object? tag)
    {
        Tag = tag;
        _toolTip = toolTip;
        SetImage(image);
        SetCaption(caption);
    }

    /// <summary>描画計画と強調色を適用する。</summary>
    public void Apply(ThumbnailDrawPlan plan, ThumbnailOptions options, uint highlightArgb)
    {
        _plan = plan;

        _shadow.Visibility = plan.Shadow is null ? Visibility.Collapsed : Visibility.Visible;
        _background.Background = plan.Highlight == ThumbnailHighlightKind.None || highlightArgb == 0
            ? null
            : SolidColorBrushCache.GetOrCreate(highlightArgb);

        _label.FontSize = plan.Label.FontSize;
        _label.Text = plan.Label.Text;
        _label.TextAlignment = TextAlignment.Center;
        _label.TextWrapping = TextWrapping.Wrap;
        _label.MaxLines = 2;
        _label.TextTrimming = TextTrimming.CharacterEllipsis;
        _label.FontWeight = plan.Label.IsBold
            ? Microsoft.UI.Text.FontWeights.SemiBold
            : Microsoft.UI.Text.FontWeights.Normal;
        _label.Padding = new Thickness(
            options.LabelHorizontalPadding,
            plan.Label.VerticalPadding,
            options.LabelHorizontalPadding,
            plan.Label.VerticalPadding);

        if (plan.Label.ForegroundArgb == 0)
        {
            _label.ClearValue(TextBlock.ForegroundProperty);
        }
        else
        {
            _label.Foreground = SolidColorBrushCache.GetOrCreate(plan.Label.ForegroundArgb);
        }

        ApplyVisual();
        InvalidateMeasure();
    }

    /// <summary>背景・影・画像を計画へ反映する。</summary>
    private void ApplyVisual()
    {
        if (_plan is not { } plan)
        {
            return;
        }

        var slot = plan.Slot;
        Width = slot.Width;
        Height = slot.Height;

        _shadow.Width = slot.Width;
        _shadow.Height = slot.Height;
        SetLeft(_shadow, -4);
        SetTop(_shadow, -4);

        _background.Width = slot.Width;
        _background.Height = slot.Height;
        SetLeft(_background, 0);
        SetTop(_background, 0);

        if (_source is not { IsDisposed: false })
        {
            _image.Source = null;
        }
        else
        {
            _cache ??= new EsReadOnlyBitmapCache();
            _image.Source = _cache.Get(_source);
        }

        _image.Width = plan.Image.Width;
        _image.Height = plan.Image.Height;
        SetLeft(_image, plan.Image.X - slot.X);
        SetTop(_image, plan.Image.Y - slot.Y);

        _label.Width = plan.Label.Bounds.Width;
        _label.Height = plan.Label.Bounds.Height;
        SetLeft(_label, plan.Label.Bounds.X - slot.X);
        SetTop(_label, plan.Label.Bounds.Y - slot.Y);
    }

    /// <summary>ツールヒントを更新する。</summary>
    private void UpdateToolTip()
    {
        ToolTipService.SetToolTip(
            this,
            new TextBlock
            {
                Text = ThumbnailPresenter.ResolveToolTipText(Caption, _toolTip),
                MaxWidth = 280,
                TextWrapping = TextWrapping.Wrap,
            });
    }

    /// <summary>子要素を計測する。</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (_plan is not { } plan)
        {
            return new Size(0, 0);
        }

        _background.Measure(new Size(plan.Slot.Width, plan.Slot.Height));
        _shadow.Measure(new Size(plan.Slot.Width, plan.Slot.Height));
        _image.Measure(new Size(plan.Image.Width, plan.Image.Height));
        _label.Measure(new Size(plan.Label.Bounds.Width, plan.Label.Bounds.Height));
        return new Size(plan.Slot.Width, plan.Slot.Height);
    }

    /// <summary>子要素を配置する。</summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_plan is not { } plan)
        {
            return finalSize;
        }

        _background.Arrange(new Rect(0, 0, plan.Slot.Width, plan.Slot.Height));
        _shadow.Arrange(new Rect(-4, -4, plan.Slot.Width + 8, plan.Slot.Height + 8));
        _image.Arrange(new Rect(
            plan.Image.X - plan.Slot.X,
            plan.Image.Y - plan.Slot.Y,
            plan.Image.Width,
            plan.Image.Height));
        _label.Arrange(new Rect(
            plan.Label.Bounds.X - plan.Slot.X,
            plan.Label.Bounds.Y - plan.Slot.Y,
            plan.Label.Bounds.Width,
            plan.Label.Bounds.Height));
        return new Size(plan.Slot.Width, plan.Slot.Height);
    }
}
