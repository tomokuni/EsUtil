using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Input;
using EsUtil.Platform.Core.Native;
using EsUtil.Platform.Core.Native.Win;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;

namespace EsUtil.Ui.WinUI3.StyledText;

/// <summary>書式バーを選択範囲の近くへ出す（<see cref="TextFormatBarHosting.Popup"/>）。</summary>
/// <remarks>
/// <b>位置の規則は提示層が単一所有する</b>: 選択の上・下の判断と置ける領域への収めは
/// <see cref="FloatingPanelPlacement"/> が決める（4 つの UI 版で同じ結果になる）。<br/>
/// <b>出す条件は本文コントロールが単一所有する</b>: ホストがバーを置く場合と同じ判断
/// （<see cref="StyledTextControl.ShouldShowFormatBar"/>）を使う。<br/>
/// <b>ポップアップの中身は 1 度だけ決める</b>: バーは項目の変更で作り直されるため、そのたびに
/// ポップアップの中身を差し替えると要素の付け替えが重なって「既に親がある」で落ちる。 中身は変わらない根
/// （<see cref="Border"/>）を 1 度だけ載せ、根の子だけを差し替える。<br/>
/// <b>ウィンドウの外へも出せる</b>: <c>ShouldConstrainToRootBounds</c> を切ると、ウィンドウの内側に
/// 収まらない位置でも表示できる（位置は本クラスがウィンドウの内側へ収める）。
/// </remarks>
/// <param name="owner">書式バーを所有する本文コントロール。</param>
internal sealed class StyledTextFormatBarPopup(StyledTextControl owner)
{
    /// <summary>パネルの外観（枠・余白・高さ）。</summary>
    private static readonly FloatingPanelAppearance s_appearance = FloatingPanelAppearance.FormatBar;

    /// <summary>バーの入れ物（ポップアップの中身。 1 度だけ載せる）。 枠と余白は外観が決める。</summary>
    private readonly Border _root = new()
    {
        Background = RichTextPainter.ToBrush(s_appearance.Background),
        BorderBrush = RichTextPainter.ToBrush(s_appearance.Border),
        BorderThickness = new Thickness(s_appearance.BorderThickness),
        CornerRadius = new CornerRadius(s_appearance.CornerRadius),
        Padding = new Thickness(
            s_appearance.Padding, s_appearance.VerticalPadding,
            s_appearance.Padding, s_appearance.VerticalPadding),
    };

    /// <summary>バーを重ねる先（アプリの画面の最上位。 初回の表示で作る）。</summary>
    /// <remarks>
    /// <b>別のウィンドウに載せない</b>: <see cref="Popup"/> は別のウィンドウとして開くため、
    /// 開いた時点と押した時点でアプリのウィンドウが非アクティブになり、本文からキーボード
    /// フォーカスが外れる（以降のキー入力が本文へ届かない。実測）。 同じウィンドウの最上位へ
    /// 重ねればフォーカスは本文のままになる。
    /// </remarks>
    private Canvas? _overlay;

    /// <summary>バーを表示中かどうか。</summary>
    private bool _isOpen;

    /// <summary>利用者が動かした後の左上（ウィンドウの座標の DIP。 まだ動かしていない場合は <see langword="null"/>）。</summary>
    private EsPoint? _manualPosition;

    /// <summary>押した位置（画面の DIP）。 ドラッグの開始の判定に使う。</summary>
    private EsPoint _pressCursor;

    /// <summary>ドラッグ開始時のバーの左上（コントロールの座標の DIP）。</summary>
    private EsPoint _dragOrigin;

    /// <summary>ドラッグ開始時のカーソルの位置（画面の DIP）。</summary>
    private EsPoint _dragOriginCursor;

    /// <summary>押したままかどうか（まだドラッグが始まっていない押下を含む）。</summary>
    private bool _pressed;

    /// <summary>ドラッグ中かどうか（<see cref="DragThreshold"/> を超えて動いた後）。</summary>
    private bool _dragging;

    /// <summary>カーソルの位置（画面の物理ピクセル）を取得する手段。</summary>
    /// <remarks>
    /// <b>ポインターの引数からは取らない</b>: ポップアップは別のウィンドウに載るため、本文のウィンドウを
    /// 基準にした位置は動かしても変わらない（実測）。 画面の位置なら基準が動かない。
    /// </remarks>
    private readonly ICursorService _cursor = new WinCursorService();

    /// <summary>バーをポップアップで表示中かどうかを取得する。</summary>
    public bool IsOpen => _isOpen;

    /// <summary>いまの状態に合わせて、バーを出し入れし、位置を合わせる。</summary>
    public void Update()
    {
        if (!owner.ShouldShowFormatBar || owner.XamlRoot is not { } root)
        {
            Close();
            return;
        }

        var bar = owner.FormatBar;
        bar.RefreshState();

        if (EnsureOverlay(root) is not { } overlay)
        {
            Close();
            return;
        }

        SetBar(bar);

        var panelSize = s_appearance.ResolvePanelSize(MeasureBar(bar));
        var origin = ResolveOrigin();
        var available = new EsRect(-origin.X, -origin.Y, root.Size.Width, root.Size.Height);

        // **動かした位置を選択より優先する**: 選択が変わるたびに元の位置へ戻すと、動かした意味が無くなる
        var position = _manualPosition is { } manual
            ? FloatingPanelPlacement.Clamp(manual, panelSize.Width, panelSize.Height, available)
            : FloatingPanelPlacement.ResolveOutside(
                ToEsRect(owner.SelectionBounds), panelSize, available, FloatingPanelPlacement.FormatBarGap);

        // **位置はウィンドウの左上を原点とする DIP**: コントロールの原点を足して重ねる先の座標へ写す
        overlay.Visibility = Visibility.Visible;
        SetPosition(new EsPoint(origin.X + position.X, origin.Y + position.Y));
        _isOpen = true;
    }

    /// <summary>バーの左上（重ねる先の座標の DIP）を設定する。</summary>
    /// <param name="position">左上の位置。</param>
    private void SetPosition(EsPoint position)
    {
        Canvas.SetLeft(_root, position.X);
        Canvas.SetTop(_root, position.Y);
    }

    /// <summary>バーを閉じる（出ていなければ何もしない）。</summary>
    public void Close()
    {
        // **中身を先に外す**: 次に載せるときに「既に親がある」で落ちないようにする
        _root.Child = null;

        // **動かした位置は捨てる**: 次に出したときは選択の位置から出す
        _manualPosition = null;
        _dragging = false;
        _pressed = false;
        _isOpen = false;

        if (_overlay is { } overlay)
        {
            overlay.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>バーを押した（まだドラッグは始めない）。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    /// <remarks>
    /// <b>押下では動かさない</b>: 押しただけで動かすと、ボタンの操作ができなくなる。 押した位置を覚えるだけで、
    /// <b>動きが <see cref="DragThreshold"/> を超えた時点</b>で初めて動かす（<see cref="OnBarPointerMoved"/>）。<br/>
    /// <b>処理済みの押下も受ける</b>: 中身（ボタン・入力欄）は押下を処理済みにするため、通常の購読では届かない。
    /// バーの全域を掴めるようにするため、処理済みも受ける。
    /// </remarks>
    private void OnBarPointerPressed(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        _ = sender;
        if (_overlay is null
            || !_cursor.TryGetCursorScreenPoint(out var screen))
        {
            return;
        }

        // **項目の押下は妨げない**: ここでは処理済みにせず、捕捉もしない（ドラッグが始まるまで項目が使える）
        // 位置はコントロールの座標で持つ（置ける領域と同じ座標系にする）
        var origin = ResolveOrigin();
        _dragOrigin = new EsPoint(
            Canvas.GetLeft(_root) - origin.X, Canvas.GetTop(_root) - origin.Y);
        _pressCursor = ToDip(screen);
        _pressed = true;
        _dragging = false;
    }

    /// <summary>バーをドラッグして動かす（動きが閾値を超えてから）。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnBarPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;
        if (!_pressed || _overlay is null || owner.XamlRoot is not { } root
            || !_cursor.TryGetCursorScreenPoint(out var screen))
        {
            return;
        }

        var cursor = ToDip(screen);
        if (!_dragging)
        {
            if (!DragThreshold.IsExceeded(_pressCursor, cursor))
            {
                return;
            }

            // **ドラッグが始まったら押下を項目から取り上げる**: 取り上げると項目は「押された」状態を
            // 失うため、離してもクリックにならない（ドラッグをボタンの操作と見なさない）
            _dragging = true;
            _dragOriginCursor = _pressCursor;
            _root.CapturePointer(e.Pointer);
        }

        var moved = FloatingPanelPlacement.ResolveDrag(_dragOrigin, _dragOriginCursor, cursor);
        var panelSize = s_appearance.ResolvePanelSize(MeasureBar(owner.FormatBar));
        var origin = ResolveOrigin();
        var available = new EsRect(-origin.X, -origin.Y, root.Size.Width, root.Size.Height);
        _manualPosition = FloatingPanelPlacement.Clamp(
            moved, panelSize.Width, panelSize.Height, available);

        SetPosition(new EsPoint(origin.X + _manualPosition.Value.X, origin.Y + _manualPosition.Value.Y));
        e.Handled = true;
    }

    /// <summary>バーを離した。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    /// <remarks>
    /// <b>ドラッグはクリックと見なさない</b>: ドラッグ中だった場合は処理済みにして、項目の解放処理
    /// （クリック）へ届かせない。
    /// </remarks>
    private void OnBarPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;
        if (!_pressed)
        {
            return;
        }

        var wasDragging = _dragging;
        _pressed = false;
        _dragging = false;
        _root.ReleasePointerCapture(e.Pointer);

        if (wasDragging)
        {
            e.Handled = true;
        }
    }

    /// <summary>画面の位置（物理ピクセル）を DIP へ写す。</summary>
    /// <param name="screen">画面の位置（物理ピクセル）。</param>
    /// <returns>画面の位置（DIP）。</returns>
    /// <remarks>ウィンドウの DIP と同じ倍率で写す（倍率が同じため差は位置だけになる）。</remarks>
    private EsPoint ToDip(EsPointInt screen)
    {
        var scale = _root.XamlRoot?.RasterizationScale is { } value && value > 0 ? value : 1;
        return new EsPoint(screen.X / scale, screen.Y / scale);
    }

    /// <summary>根へバーを載せる（既に載っていれば何もしない）。</summary>
    /// <param name="bar">書式バー。</param>
    private void SetBar(IStyledTextFormatBar bar)
    {
        if (ReferenceEquals(_root.Child, bar.View))
        {
            return;
        }

        // **1 つの要素は 1 つの親しか持てない**: ホストのレイアウトに残っていれば外してから載せる
        DetachFromParent(bar.View);
        _root.Child = bar.View;

        // **バーはフォーカスを取らない**: 中のボタンがフォーカスを取ると本文からキーボード
        // フォーカスが外れ、以降のキー入力が本文へ届かない（実測）。 操作は押下だけで行う。
        PrepareForPointerOperation(bar.View);
    }

    /// <summary>バーの中身を、本文のフォーカスを奪わないように整える。</summary>
    /// <param name="element">対象の要素。</param>
    /// <remarks>
    /// <b>フォーカスを取らせない</b>: 中の要素がフォーカスを取ると本文からキーボード フォーカスが
    /// 外れ、以降のキー入力が本文へ届かない（実測）。 操作は押下だけで行う。
    /// </remarks>
    private static void PrepareForPointerOperation(DependencyObject element)
    {
        if (element is Control control)
        {
            control.IsTabStop = false;
            control.AllowFocusOnInteraction = false;
        }

        var count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < count; i++)
        {
            PrepareForPointerOperation(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(element, i));
        }
    }

    /// <summary>バーを以前の親から外す（1 つの要素は 1 つの親しか持てない）。</summary>
    /// <param name="view">バーの画面要素。</param>
    private static void DetachFromParent(FrameworkElement view)
    {
        switch (view.Parent)
        {
            case Panel panel:
                panel.Children.Remove(view);
                break;
            case Border border when ReferenceEquals(border.Child, view):
                border.Child = null;
                break;
            case ContentControl content when ReferenceEquals(content.Content, view):
                content.Content = null;
                break;
            default:
                break;
        }
    }

    /// <summary>バーを重ねる先を用意する（既にあれば使い回す）。</summary>
    /// <param name="root">XAML のルート。</param>
    /// <returns>重ねる先。 用意できない場合は <see langword="null"/>。</returns>
    /// <remarks>
    /// <b>根のパネルへ直接足す</b>: 全面を覆う要素を挟むと本文への押下を吸ってしまう。 重ねる先の
    /// <see cref="Canvas"/> は背景を持たないため、バーの外側の押下はそのまま本文へ届く。
    /// </remarks>
    private Canvas? EnsureOverlay(XamlRoot root)
    {
        if (root.Content is not Panel panel)
        {
            return null;
        }

        if (_overlay is { } existing)
        {
            if (!ReferenceEquals(existing.Parent, panel))
            {
                if (existing.Parent is Panel previous)
                {
                    previous.Children.Remove(existing);
                }

                panel.Children.Add(existing);
            }

            return existing;
        }

        var overlay = new Canvas();
        _overlay = overlay;
        panel.Children.Add(overlay);

        // **格子の全セルにまたがらせる**: アプリの根が格子のとき、1 つのセルへ置くとそのセルの
        // 内側だけに切られて見えなくなる（実測）。
        if (panel is Grid grid)
        {
            Grid.SetColumn(overlay, 0);
            Grid.SetRow(overlay, 0);
            Grid.SetColumnSpan(overlay, Math.Max(1, grid.ColumnDefinitions.Count));
            Grid.SetRowSpan(overlay, Math.Max(1, grid.RowDefinitions.Count));
        }

        overlay.Children.Add(_root);

        // **バーのどこを掴んでも動かせるようにする**: 中身（ボタン・入力欄）は押下を処理済みにするため、
        // 通常の購読では届かない。 処理済みも受け、動かしたときだけドラッグとする
        _root.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(OnBarPointerPressed), handledEventsToo: true);
        _root.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler(OnBarPointerMoved), handledEventsToo: true);
        _root.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler(OnBarPointerReleased), handledEventsToo: true);

        // **中身ができてから整える**: 作った直後は中の要素がまだ実体化しておらず、走査しても何も無い。
        // 最初のレイアウトが済んだ時点で 1 度だけ整える。
        _root.LayoutUpdated += OnRootLayoutUpdated;
        return overlay;
    }

    /// <summary>最初のレイアウトが済んだ時点で、バーの中身をフォーカスを取らないよう整える。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">イベントの引数。</param>
    private void OnRootLayoutUpdated(object? sender, object e)
    {
        _ = sender;
        _ = e;
        _root.LayoutUpdated -= OnRootLayoutUpdated;
        if (_root.Child is { } content)
        {
            PrepareForPointerOperation(content);
        }
    }

    /// <summary>このコントロールの左上（ウィンドウの座標の DIP）を求める。</summary>
    /// <returns>左上の位置。 求められない場合は原点。</returns>
    private Windows.Foundation.Point ResolveOrigin()
        => owner.TransformToVisual(null) is { } transform ? transform.TransformPoint(default) : default;

    /// <summary>バーの実寸（DIP）を測る。</summary>
    /// <param name="bar">書式バー。</param>
    /// <returns>実寸。 測れない場合は希望寸法。</returns>
    /// <remarks>
    /// <b>中身を測ってから出す</b>: 出した直後の実寸は 0 のため、それだけで位置を決めると画面の外へ出る。
    /// </remarks>
    private static EsSize MeasureBar(IStyledTextFormatBar bar)
    {
        bar.View.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        var desired = bar.View.DesiredSize;
        var width = desired.Width > 0 ? desired.Width : bar.PreferredWidth;
        var height = desired.Height > 0 ? desired.Height : TextFormatBarLayout.ItemHeight;
        return new EsSize(Math.Max(1, width), Math.Max(1, height));
    }

    /// <summary>WinUI 3 の矩形を本層の矩形へ写す。</summary>
    /// <param name="rect">WinUI 3 の矩形。</param>
    /// <returns>本層の矩形。</returns>
    private static EsRect ToEsRect(Windows.Foundation.Rect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);
}
