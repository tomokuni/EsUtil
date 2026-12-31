using EsUtil.Feature.Marquee;
using EsUtil.Feature.StyledText.WinUI3;
using System.Buffers;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.System;
using EsUtil.Feature.Annotation.Logging;
using EsUtil.Platform.WinUI3;

namespace EsUtil.Feature.Annotation.WinUI3;

/// <summary>注釈レイヤーの描画と入力（WinUI 3 版）。</summary>
/// <remarks>
/// <b>描画の順序</b>: 画像 → 注釈 → 選択枠 → しっぽのハンドル（画像と注釈は元画像ピクセル、選択枠は DIP）。<br/>
/// <b>入力は 1 本の経路</b>: 押下 → しっぽの先端 → ハンドル → 注釈の本体（Marquee へ転送）→ 背景の順に判定する
/// （判断はコアと Marquee の提示層が単一所有する）。
/// </remarks>
public sealed partial class AnnotationLayerControl
{
    /// <summary>ポインター キャプチャ中のポインター（解放に使う）。</summary>
    private Microsoft.UI.Xaml.Input.Pointer? _capturedPointer;

    /// <summary>注釈の無い場所でドラッグしている間かどうか（プレビューのパンへ渡す）。</summary>
    private bool _isPreviewDragging;

    /// <summary>ダブルクリックの判定（時間と距離の規則は共通基盤が単一所有する）。</summary>
    private readonly DoubleClickTracker _doubleClick = new();

    /// <summary>再描画する（画像・注釈・選択枠を今の状態へ合わせる）。</summary>
    public void InvalidateRender()
    {
        var (scale, offset) = ResolveImageTransform();

        ApplyImageSource();
        if (!ShowImage)
        {
            _image.Visibility = Visibility.Collapsed;
        }
        else if (_image.Source is not null && ActualWidth > 0 && ActualHeight > 0)
        {
            _image.Width = SourcePixelWidth * scale;
            _image.Height = SourcePixelHeight * scale;
            _image.Margin = new Thickness(offset.X, offset.Y, 0, 0);
            _image.Visibility = Visibility.Visible;
        }
        else
        {
            _image.Visibility = Visibility.Collapsed;
        }

        // **変換中の文字列はここでは扱わない**: 編集中の本文は本文コントロールが描く
        var plan = _presenter.ResolveDrawPlan(_session.Document, MeasureText, _session.SelectedId);

        // **本文を 2 か所で描かない**: 本文コントロールを重ねている間は、その吹き出しの本文を
        // 本レイヤーが描くと、変換中の文字列の分だけ後ろの文字がずれて二重に写る（実測）。
        AnnotationPainter.Draw(
            _shapes,
            plan,
            scale,
            offset.X,
            offset.Y,
            _externalTextId,
            MeasureText);

        DrawSelection();
        Clip = new RectangleGeometry
        {
            Rect = new Windows.Foundation.Rect(0, 0, Math.Max(0, ActualWidth), Math.Max(0, ActualHeight)),
        };

    }

    /// <summary>表示用の画像を作り直す（同じ画像なら作り直さない）。</summary>
    private void ApplyImageSource()
    {
        if (_imageBitmap is not null || Source is not { IsDisposed: false } source)
        {
            _image.Source = _imageBitmap;
            return;
        }

        var bitmap = new WriteableBitmap(source.Width, source.Height);
        var pixels = source.ReadOnlyPixels;
        var rented = ArrayPool<byte>.Shared.Rent(pixels.Length);
        try
        {
            pixels.CopyTo(rented);
            using var stream = bitmap.PixelBuffer.AsStream();
            stream.Write(rented.AsSpan(0, pixels.Length));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }

        _imageBitmap = bitmap;
        _image.Source = bitmap;
    }

    /// <summary>Marquee の要求に従ってポインター キャプチャを取得・解放する。</summary>
    /// <param name="capture">取得する場合は <see langword="true"/>。</param>
    internal void ApplyPointerCapture(bool capture)
    {
        if (capture)
        {
            if (_capturedPointer is { } pointer)
            {
                CapturePointer(pointer);
            }

            return;
        }

        if (_capturedPointer is { } captured)
        {
            ReleasePointerCapture(captured);
        }
    }

    /// <summary>選択枠としっぽのハンドルを描く。</summary>
    private void DrawSelection()
    {
        if (_session.SelectedId is null)
        {
            AnnotationPainter.DrawSelection(
                _selection, [], AnnotationDefaults.FrameAppearance.Border, null, AnnotationDefaults.FrameAppearance.Border,
                AnnotationDefaults.FrameAppearance.Border, _marquee.Options.HandleBorderThickness);
            return;
        }

        var plan = _marquee.ResolveDrawPlan(
            new EsSize(Math.Max(0, ActualWidth), Math.Max(0, ActualHeight)),
            AnnotationMarqueeMetrics.MeasureText,
            false);

        // **本文を編集中は破線だけを描く**: ハンドルは動かせないため出さない。 代わりに「どの注釈を
        // 編集中か」を破線で示す（規則は提示層の AnnotationEditingOutline が単一所有する）。
        // 編集中はマーキーの選択を解除している（枠を出さない）ため、矩形は文書と表示倍率から求める。
        if (IsEditing && Selected is { } editingItem)
        {
            // 前のフレームのハンドルを残さない（残すと「動かせる枠」に見える）
            _selection.Children.Clear();

            var (editScale, editOffset) = ResolveImageTransform();
            var outline = AnnotationEditingOutline.Resolve(
                AnnotationEditingOutline.ResolveSourceRect(editingItem), editScale, editOffset);
            var outlineRect = new Microsoft.UI.Xaml.Shapes.Rectangle
            {
                Width = outline.Width,
                Height = outline.Height,
                Stroke = RichTextPainter.ToBrush(_selectionAppearance.BorderColor),
                StrokeThickness = AnnotationEditingOutline.Thickness,
                StrokeDashArray = [.. AnnotationEditingOutline.DashPattern],
            };
            Canvas.SetLeft(outlineRect, outline.X);
            Canvas.SetTop(outlineRect, outline.Y);
            _selection.Children.Add(outlineRect);
            return;
        }

        var handles = plan.Handles is { } value
            ? new List<EsRect>(8)
            : null;

        if (plan.Handles is { } source)
        {
            for (var i = 0; i < 8; i++)
            {
                handles!.Add(source.HandleDipRects[i]);
            }
        }

        // ポインターの形を決めるのに使う（描いた値と同じ値を使い、判定と見た目をずらさない）
        _handleDipRects = handles;

        AnnotationPainter.DrawSelection(
            _selection,
            plan.BorderDipRects,
            plan.Appearance.BorderColor,
            handles,
            plan.Appearance.HandleColor,
            plan.Appearance.HandleBorderColor,
            _marquee.Options.HandleBorderThickness);

        if (GetTailHandleCenterDip() is not { } center)
        {
            return;
        }

        var size = HandleSize;
        var handle = new Microsoft.UI.Xaml.Shapes.Rectangle
        {
            Width = size,
            Height = size,
            Fill = RichTextPainter.ToBrush(plan.Appearance.HandleColor),
            Stroke = RichTextPainter.ToBrush(plan.Appearance.HandleBorderColor),
            StrokeThickness = _marquee.Options.HandleBorderThickness,
        };

        Canvas.SetLeft(handle, center.X - (size / 2));
        Canvas.SetTop(handle, center.Y - (size / 2));
        _selection.Children.Add(handle);
    }

    /// <summary>しっぽの先端のハンドルの中心（DIP）を求める。</summary>
    /// <returns>中心の座標。 吹き出しを選んでいない場合は <see langword="null"/>。</returns>
    private EsPoint? GetTailHandleCenterDip()
    {
        if (Selected is not BubbleAnnotation bubble)
        {
            return null;
        }

        return ToClientDip(bubble.Tail.Tip);
    }

    /// <summary>ポインターが押されたときの処理。</summary>
    /// <param name="sender">イベントの送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;

        var point = e.GetCurrentPoint(this);
        var position = new EsPoint(point.Position.X, point.Position.Y);
        _core.Logger.LogPointerPressed(ToSource(position), 1, prefix: _core.LogPrefix);

        // 押下をホストへ知らせる（表示中のメニューを外側の押下で閉じるために使う）
        RaisePreviewGesture(AnnotationPreviewGesture.Press, point.Position, 1, 0);

        if (point.Properties.IsRightButtonPressed)
        {
            HandleRightButton(position);
            e.Handled = true;
            return;
        }

        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _ = Focus(FocusState.Pointer);

        // 押下中の座標変換を固定する（ドラッグ中に倍率が変わってもカーソルと 1:1 で動かす）
        FreezeTransform();

        // 押下から始まる操作（移動・サイズ変更・しっぽの移動）を 1 手として記録する
        _session.BeginChange();

        var source = ToSource(position);
        var isDoubleClick = _doubleClick.IsDoubleClick(position, DateTimeOffset.UtcNow);

        if (IsEditing)
        {
            // 本文の編集中は、本文の外側の押下で編集を終える（内側の押下は本文コントロールが受ける）
            if (Selected is BubbleAnnotation editingBubble
                && editingBubble.Bounds.Contains(source)
                && _externalTextId is not null)
            {
                _session.CancelChange();
                e.Handled = true;
                return;
            }

            EndEdit();
        }

        // **しっぽ → ハンドル → 本体の優先順は 1 か所で決める**（ポインターの形と同じ判定を使う）
        var kind = ResolvePointerKind(position.ToWinUIPoint());

        if (kind == AnnotationPointerKind.Tail)
        {
            CapturePointerHere(e);
            _isDraggingTail = true;
            e.Handled = true;
            return;
        }

        if (AnnotationPointerPolicy.IsResize(kind))
        {
            CapturePointerHere(e);
            _marquee.HandlePointerPressed(source, 1);
            e.Handled = true;
            return;
        }

        if (AnnotationHitTest.HitTest(_session.Document, source) is not { } hit)
        {
            _session.SelectItem(null);

            // 注釈の無い場所はプレビューの操作（パン・ダブルクリック）へ渡す
            if (isDoubleClick)
            {
                RaisePreviewGesture(AnnotationPreviewGesture.DoubleClick, point.Position, 2, 0);
                return;
            }

            _isPreviewDragging = true;
            RaisePreviewGesture(AnnotationPreviewGesture.DragStart, point.Position, 1, 0);
            e.Handled = true;
            return;
        }

        _session.SelectItem(hit.Id);
        if (isDoubleClick && hit is BubbleAnnotation)
        {
            CapturePointerHere(e);
            TryBeginEdit();
            e.Handled = true;
            return;
        }

        CapturePointerHere(e);
        _marquee.HandlePointerPressed(source, 1);
        e.Handled = true;
    }

    /// <summary>ポインターのキャプチャを取得する（注釈の操作を始めるときだけ呼ぶ）。</summary>
    /// <param name="e">押下の引数。</param>
    /// <remarks>
    /// <b>注釈の無い場所ではキャプチャしない</b>: プレビューのパンはキャプチャ不要であり、
    /// キャプチャが残るとカーソルがウィンドウへ掴まれたままになる。
    /// </remarks>
    private void CapturePointerHere(PointerRoutedEventArgs e)
    {
        _capturedPointer = e.Pointer;
        CapturePointer(e.Pointer);
    }

    /// <summary>ポインターが動いたときの処理。</summary>
    /// <param name="sender">イベントの送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;

        var point = e.GetCurrentPoint(this);
        var source = ToSource(new EsPoint(point.Position.X, point.Position.Y));
        _lastPointerSource = source;

        // **ボタンを押していない移動では何も動かさない**: 捕捉の解放や Up の取りこぼしで
        // 「押していないのにドラッグ中」の状態が残ると、ホバーだけで枠線や注釈が動き続ける。
        // 押下中だけ動かす。
        var isPressed = point.Properties.IsLeftButtonPressed;


        if (_isDraggingTail)
        {
            if (!isPressed)
            {
                _isDraggingTail = false;
                _session.CommitChange();
                InvalidateRender();
                return;
            }

            if (Selected is BubbleAnnotation)
            {
                _session.TrySetTailTip(source, TailGrabMarginSource());
                InvalidateRender();
            }

            return;
        }

        // 注釈の無い場所を押したまま動かしたら、プレビューのパンへ渡す
        if (_isPreviewDragging)
        {
            RaisePreviewGesture(AnnotationPreviewGesture.DragMove, point.Position, 1, 0);
            return;
        }

        if (isPressed)
        {
            _marquee.HandlePointerMoved(source);
        }
        else if (_marquee.CreateSnapshot(source).State is MarqueeInteractionState.Dragging
            or MarqueeInteractionState.DraggingNudging)
        {
            _marquee.HandlePointerReleased(source);
        }

        // 注釈の上に無い間は、プレビューのホバー表示（座標・自動切り出しの強調）へ位置を渡す
        if (!HitTest(point.Position))
        {
            RaisePreviewGesture(AnnotationPreviewGesture.Hover, point.Position, 1, 0);
        }

        // **ポインターの形で「何ができるか」を示す**（規則はコアの AnnotationPointerPolicy が単一所有する）
        if (!isPressed)
        {
            ApplyHoverCursor(point.Position);
        }

        InvalidateRender();
    }

    /// <summary>ポインターが離されたときの処理。</summary>
    /// <param name="sender">イベントの送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;

        // 押下中に固定した変換を解除する
        ReleaseTransform();

        var point = e.GetCurrentPoint(this);
        var source = ToSource(new EsPoint(point.Position.X, point.Position.Y));
        _core.Logger.LogPointerReleased(source, _session.SelectedId is not null, prefix: _core.LogPrefix);

        if (_isSelectingText)
        {
            _isSelectingText = false;
            InvalidateRender();
        }
        else if (_isPreviewDragging)
        {
            _isPreviewDragging = false;
            RaisePreviewGesture(AnnotationPreviewGesture.DragEnd, point.Position, 1, 0);
        }
        else if (_isDraggingTail)
        {
            _isDraggingTail = false;
            _session.CommitChange();
            InvalidateRender();
        }
        else
        {
            _marquee.HandlePointerReleased(source);
        }

        if (_capturedPointer is { } captured)
        {
            ReleasePointerCapture(captured);
            _capturedPointer = null;
        }

        InvalidateRender();
    }

    /// <summary>キーが押されたときの処理（本文の編集・削除・nudge）。</summary>
    /// <param name="sender">イベントの送信元。</param>
    /// <param name="e">キーの引数。</param>
    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        _ = sender;

        // キーの割り当て（Ctrl+Z / Ctrl+Y・Delete・Enter・矢印キー）は AnnotationKeyPolicy が単一所有する
        // （ゲームパッドの A は Enter と同じ操作として扱う）
        var key = e.Key == VirtualKey.GamepadA ? VirtualKey.Enter : e.Key;
        var command = AnnotationKeyPolicy.Resolve(
            key.ToEsKey(), IsDown(VirtualKey.Control), IsEditing, Selected is BubbleAnnotation);
        switch (command)
        {
            case AnnotationKeyCommand.Undo:
                e.Handled = TryUndo();
                return;
            case AnnotationKeyCommand.Redo:
                e.Handled = TryRedo();
                return;
            case AnnotationKeyCommand.Delete:
                e.Handled = TryDeleteSelected();
                return;
            case AnnotationKeyCommand.BeginEdit:
                TryBeginEdit();
                e.Handled = true;
                return;
            case AnnotationKeyCommand.Nudge:
                _session.BeginChange();
                e.Handled = _marquee.TryHandleKeyDown(key.ToEsKey(), _lastPointerSource);
                _session.CommitChange();
                InvalidateRender();
                return;
        }
    }

    /// <summary>修飾キーが押されているかどうかを判定する。</summary>
    /// <param name="key">修飾キー。</param>
    /// <returns>押されている場合は <see langword="true"/>。</returns>
    private static bool IsDown(VirtualKey key)
    {
        var state = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key);
        return (state & Windows.UI.Core.CoreVirtualKeyStates.Down) == Windows.UI.Core.CoreVirtualKeyStates.Down;
    }

    /// <summary>右クリックを処理する（注釈の上なら編集パネルを出す。 注釈の外なら追加メニューを要求する）。</summary>
    /// <param name="position">位置（DIP）。</param>
    private void HandleRightButton(EsPoint position)
    {
        // 外観フライアウトは注釈（枠線・吹き出し）の上を右クリックしたときだけ出す。
        // 注釈の外は「枠線・吹き出しを追加」のメニューにする（選択も解除する）。
        // 追加できるのは画像の内側だけである（規則はコアの AnnotationContextMenuPolicy が単一所有する）
        var target = AnnotationContextMenuPolicy.Resolve(_session.Document, ToSource(position));
        if (target.Action == AnnotationContextAction.ShowStyleEditor)
        {
            if (!string.Equals(_session.SelectedId, target.ItemId, StringComparison.Ordinal))
            {
                _session.SelectItem(target.ItemId);
            }

            _styleEditorX = position.X;
            _styleEditorY = position.Y;

            ShowStyleEditor(isFromPointer: true);
            return;
        }

        _session.SelectItem(null);
        if (target.Action == AnnotationContextAction.ShowAddMenu)
        {
            RaiseAddMenuRequested(position.X, position.Y);
        }
    }

    /// <summary>プレビューへ操作を渡す。</summary>
    /// <param name="gesture">操作の種類。</param>
    /// <param name="position">位置（ローカル DIP）。</param>
    /// <param name="clickCount">クリック回数。</param>
    /// <param name="wheelDelta">ホイールの移動量。</param>
    private void RaisePreviewGesture(
        AnnotationPreviewGesture gesture,
        Windows.Foundation.Point position,
        int clickCount,
        int wheelDelta)
        => PreviewGestureRequested?.Invoke(
            this,
            new AnnotationPreviewGestureEventArgs(
                gesture,
                position.X,
                position.Y,
                clickCount,
                wheelDelta,
                IsDown(VirtualKey.Shift),
                IsDown(VirtualKey.Control)));

    /// <summary>ホイールが回されたときの処理（ズーム・スクロールはプレビューへ渡す）。</summary>
    /// <param name="sender">イベントの送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnPointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;

        RaisePreviewGesture(
            AnnotationPreviewGesture.Wheel,
            e.GetCurrentPoint(this).Position,
            1,
            e.GetCurrentPoint(this).Properties.MouseWheelDelta);
        e.Handled = true;
    }

    /// <summary>ホバー中のポインターの形を決めて適用する。</summary>
    /// <param name="position">位置（ローカル DIP）。</param>
    private void ApplyHoverCursor(Windows.Foundation.Point position)
    {
        var kind = ResolvePointerKind(position);

        ProtectedCursor = Microsoft.UI.Input.InputSystemCursor.Create(kind switch
        {
            AnnotationPointerKind.Move => Microsoft.UI.Input.InputSystemCursorShape.SizeAll,
            AnnotationPointerKind.ResizeTop or AnnotationPointerKind.ResizeBottom
                => Microsoft.UI.Input.InputSystemCursorShape.SizeNorthSouth,
            AnnotationPointerKind.ResizeLeft or AnnotationPointerKind.ResizeRight
                => Microsoft.UI.Input.InputSystemCursorShape.SizeWestEast,
            AnnotationPointerKind.ResizeTopLeft or AnnotationPointerKind.ResizeBottomRight
                => Microsoft.UI.Input.InputSystemCursorShape.SizeNorthwestSoutheast,
            AnnotationPointerKind.ResizeTopRight or AnnotationPointerKind.ResizeBottomLeft
                => Microsoft.UI.Input.InputSystemCursorShape.SizeNortheastSouthwest,
            AnnotationPointerKind.Tail => Microsoft.UI.Input.InputSystemCursorShape.Hand,
            _ => Microsoft.UI.Input.InputSystemCursorShape.Arrow,
        });
    }

    /// <summary>ポインターが領域から外れたときの処理（プレビューのホバー表示を消す）。</summary>
    /// <param name="sender">イベントの送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;

        // 外へ出たら既定の形へ戻す（戻さないと移動の合図が残る）
        ProtectedCursor = Microsoft.UI.Input.InputSystemCursor.Create(Microsoft.UI.Input.InputSystemCursorShape.Arrow);

        if (!_isPreviewDragging && !IsEditing)
        {
            RaisePreviewGesture(AnnotationPreviewGesture.Leave, e.GetCurrentPoint(this).Position, 1, 0);
        }
    }

    /// <summary>位置（DIP）で示される操作の種類を求める（しっぽ → ハンドル → 本体の優先順）。</summary>
    /// <param name="position">位置（ローカル DIP）。</param>
    /// <returns>操作の種類。 注釈の上でない場合は <see cref="AnnotationPointerKind.None"/>。</returns>
    private AnnotationPointerKind ResolvePointerKind(Windows.Foundation.Point position)
    {
        var transform = _frozenTransform ?? ResolveImageTransform();
        var dip = new EsPoint(position.X, position.Y);
        return AnnotationPointerPolicy.Resolve(
            _session.Document,
            _session.SelectedId,
            transform.ToSource(dip),
            dip,
            _handleDipRects,
            transform.ToSourceRadius(TailHandleRadiusDip));
    }

    /// <summary>しっぽの先端を掴む距離を元画像ピクセルで求める（画面の DIP で一定の大きさを保つ）。</summary>
    /// <returns>掴む距離（元画像ピクセル）。</returns>
    /// <remarks>端の余白はドラッグの目標にだけ使い、保存する値へ UI の都合を持ち込まない。</remarks>
    private double TailGrabMarginSource()
        => (_frozenTransform ?? ResolveImageTransform()).ToSourceRadius(TailHandleRadiusDip);

    /// <summary>Marquee からの通知を文書へ反映する（移動・サイズ変更）。</summary>
    /// <param name="notice">通知。</param>
    private void OnMarqueeNotice(MarqueeNotice notice)
    {
        if (notice.Kind is not (MarqueeNoticeKind.SelectionChanged or MarqueeNoticeKind.SelectionCompleted))
        {
            return;
        }

        // 画像の外へは出さない（収める規則と再入の防止は提示層の AnnotationMarqueeSelection が単一所有する）
        if (!_marqueeSelection.TryApplyBounds(notice.Snapshot.SelectionSourceRect))
        {
            return;
        }

        InvalidateRender();
    }

    /// <summary>選択枠を文書の選択へつなぐ窓口。</summary>
    /// <param name="owner">対象のレイヤー。</param>
    private sealed class MarqueePort(AnnotationLayerControl owner) : IAnnotationMarqueePort
    {
        /// <inheritdoc/>
        public void ClearSelection() => owner._marquee.ClearSelection();

        /// <inheritdoc/>
        public void SetSelection(EsRect rect) => owner._marquee.SetSelection(rect);
    }
}