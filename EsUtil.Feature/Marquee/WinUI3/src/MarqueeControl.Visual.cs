using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core;
using EsUtil.Platform.WinUI3.Drawing;
using EsUtil.Platform.WinUI3.Imaging;
using EsUtil.Feature.Marquee.WinUI3.Internal;
using EsUtil.Feature.Marquee.WinUI3.Logging;
using Microsoft.UI.Xaml;

namespace EsUtil.Feature.Marquee.WinUI3;

/// <summary>MarqueeControl の描画処理（partial 分割）。</summary>
/// <remarks>
/// <b>描画の手順は提示層が単一所有する</b>: 層の順序と描画 API への写し方は描画計画（<see cref="MarqueeDrawPlan"/>）が持ち、<br/>
/// 本クラスは自 UI の要素へ写すだけである（<see cref="MarqueeVisualLayer"/>）。<br/>
/// ラベルは文字の実寸を測るエンジンと表示するエンジンを一致させるため、<see cref="TextMeasure"/> で測る。<br/>
/// 背景は塗らない（透明のままにして下の画像を透かす）。
/// </remarks>
public sealed partial class MarqueeControl
{
    /// <summary>表示の層（子要素の順序が描画順になる）。</summary>
    private readonly MarqueeVisualLayer _visual = new();

    /// <summary>直近に解決した描画計画（null = 未解決）。</summary>
    private MarqueeDrawPlan? _frame;

    /// <summary>描画計画の解決で使う文字の実寸の測定（計測の失敗をログへ記録する）。</summary>
    private Func<string, double, EsSize>? _measureText;

    /// <summary>直近に解決した描画計画の基準サイズ（DIP）。</summary>
    private EsSize _frameSize;

    /// <summary>直近に解決したときポインターが本コントロールの上にあったかどうか（計画の再解決の判定に使う）。</summary>
    /// <remarks>
    /// カーソル座標ラベルはポインターが領域の外にある間は描かないため、出入りで計画が変わる<br/>
    /// （サイズだけを判定にすると、出入りしても古い計画のままラベルが残る）。
    /// </remarks>
    private bool _framePointerOver;

    /// <summary>描画内容の再解決と、描画面の再描画を要求する（描画に関わる変更の唯一の入口）。</summary>
    /// <remarks>
    /// 本 UI の面は <see cref="MarqueeVisualLayer"/> が所有し、要素の更新が描画の要求である<br/>
    /// （更新の要求は本メソッドへ集約し、呼び出し側へ要素の更新を直接書かせない）。<br/>
    /// 保持している描画計画を破棄し、次の描画で最新の状態を反映する。
    /// </remarks>
    public void InvalidateRender()
    {
        InvalidateFrame();
        ApplyVisual();
    }

    /// <summary>表示を最新の状態へ反映する（要素の更新の唯一の入口）。</summary>
    /// <remarks>
    /// 描画計画（描画層が解決した幾何・外観・層の順序）を公開プロパティから組み立て、要素へ写す。<br/>
    /// <b>要素の順序が描画順になる</b>（図形 → ホストの追加分 → ラベル）。<br/>
    /// <b>追加描画も要素として置く</b>: 描画 API は公開せず、
    /// 現在は <see cref="MarqueeRenderedEventArgs.AddRect"/> で受け取った矩形を追加の層へ置く。
    /// </remarks>
    private void ApplyVisual()
    {
        try
        {
            var plan = CurrentFrame(new EsSize(ActualWidth, ActualHeight));

            // 層は自コントロールの全域を占める（Canvas の子は自分の希望サイズで配置されるため、明示する）
            _visual.Width = ActualWidth;
            _visual.Height = ActualHeight;

            // 層の順序と描画内容は MarqueeVisualLayer が計画に従って写す
            _visual.Apply(plan);

            var args = new MarqueeRenderedEventArgs(new DrawList(), plan);
            Raise(Rendered, args);
            _visual.ApplyOverlay(args.Overlay);
            _visual.ApplyOverlayTexts(args.Texts);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 表示の例外はアプリを落とさずログへ記録する（要素は中途半端な状態になりうるが、次の更新で復帰する）
            Logger.LogUpdateError(ex, prefix: _logPrefix);
        }
    }

    /// <summary>1 フレーム分の描画計画を解決して保持する（同じ基準サイズでは再解決しない）。</summary>
    /// <param name="clientSize">描画領域のサイズ（DIP。 DIP 換算済みの描画先サイズ）。</param>
    /// <returns>そのフレームの描画計画。</returns>
    /// <remarks>
    /// 解決を 2 回行うと、選択矩形・装飾・ラベル文言の解決と確保が 1 フレームで重複する。<br/>
    /// 実寸の測定は表示する要素と同じエンジンで行うため、本層が <see cref="TextMeasure"/> を渡す<br/>
    /// （配置の計算（クランプ）は提示層が単一所有する。 背景の矩形は測定結果から解決されるため、<br/>
    /// 測定と描画が同じエンジンでないと文字が背景からはみ出して切れる）。<br/>
    /// 状態が変わると <see cref="InvalidateFrame"/> が破棄し、次の解決で最新の状態を反映する。
    /// </remarks>
    private MarqueeDrawPlan ResolveFrame(EsSize clientSize)
    {
        // 押下中は領域の外へ出ても座標が要る（ドラッグの座標は外でも意味を持つ）
        var isPointerOver = _isPointerOver || CurrentSnapshot.IsMouseDown;
        if (_frame is not { } cached || _frameSize != clientSize || _framePointerOver != isPointerOver)
        {
            cached = _marquee.ResolveDrawPlan(clientSize, _measureText ??= MeasureText, isPointerOver);
            cached = DrawPlanResolver?.Invoke(cached) ?? cached;
            _frame = cached;
            _frameSize = clientSize;
            _framePointerOver = isPointerOver;
        }

        return cached;
    }

    /// <summary>描画計画の解決で使う文字の実寸を測る（エンジンを使えない場合は例外をログへ記録して近似値を返す）。</summary>
    /// <param name="text">測る文言。</param>
    /// <param name="fontSize">文字サイズ（DIP）。</param>
    /// <returns>文字の実寸（DIP）。</returns>
    private EsSize MeasureText(string text, double fontSize)
    {
        var size = TextMeasure.Measure(text, fontSize, out var failure);
        if (failure is not null)
        {
            Logger.LogMeasureFallback(failure, text.Length, prefix: _logPrefix);
        }

        return size;
    }

    /// <summary>保持している描画計画を取得する（未解決・サイズ変更の場合のみ解決する）。</summary>
    /// <param name="clientSize">描画領域のサイズ（DIP）。</param>
    /// <returns>そのフレームの描画計画。</returns>
    /// <remarks>
    /// <b>サイズが変わったら解決し直す</b>: レイアウト前（<c>ActualWidth</c> = 0）に解決した計画は
    /// 幅・高さが 0 であり、それを保持したままだと**暗転も枠も描かれない**
    /// （マウスを動かして初めて暗くなる）。
    /// </remarks>
    private MarqueeDrawPlan CurrentFrame(EsSize clientSize)
        => _frame is { } cached && _frameSize == clientSize
            && _framePointerOver == (_isPointerOver || CurrentSnapshot.IsMouseDown)
            ? cached
            : ResolveFrame(clientSize);

    /// <summary>保持している描画計画を破棄する（次の解決で最新の状態を反映する）。</summary>
    private void InvalidateFrame() => _frame = null;

    /// <summary>読み込み時に表示倍率の変化を購読し、現在の倍率を反映する。</summary>
    /// <param name="sender">イベント送信元（本コントロール）。</param>
    /// <param name="e">読み込みイベント。</param>
    /// <remarks>購読は解除してから登録する（読み込みと破棄が繰り返されても二重購読しない）。</remarks>
    private void OnControlLoaded(object sender, RoutedEventArgs e)
    {
        if (XamlRoot is { } root)
        {
            root.Changed -= OnXamlRootChanged;
            root.Changed += OnXamlRootChanged;
        }

        RefreshVisual();

        // レイアウトで大きさが決まった時点で描き直す（レイアウト前の計画は幅・高さが 0 のため）
        SizeChanged -= OnControlSizeChanged;
        SizeChanged += OnControlSizeChanged;
    }

    /// <summary>大きさが変わったときに描き直す。</summary>
    /// <param name="sender">イベント送信元（本コントロール）。</param>
    /// <param name="e">サイズ変更イベント。</param>
    private void OnControlSizeChanged(object sender, SizeChangedEventArgs e) => InvalidateRender();

    /// <summary>破棄時に表示倍率の変化の購読を解除する。</summary>
    /// <param name="sender">イベント送信元（本コントロール）。</param>
    /// <param name="e">破棄イベント。</param>
    private void OnControlUnloaded(object sender, RoutedEventArgs e)
    {
        if (XamlRoot is { } root)
        {
            root.Changed -= OnXamlRootChanged;
        }
    }

    /// <summary>XAML のルートの変化（表示倍率・サイズ）に追従する。</summary>
    /// <param name="sender">変化した XAML のルート。</param>
    /// <param name="args">変更内容。</param>
    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => RefreshVisual();

    /// <summary>XAML のルートの変化（表示倍率・サイズ）に追従して要素を組み直す。</summary>
    /// <remarks>
    /// 描画は DIP で行うため倍率を保持しないが、文字は XAML が DPI に応じて描くため、要素を組み直して<br/>
    /// 最新の状態を反映する（モニター間の移動で表示が古いまま残らない）。
    /// </remarks>
    private void RefreshVisual() => ApplyVisual();
}
