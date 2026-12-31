using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.AreaSelector.AvaloniaUI;

/// <summary>ポインター位置イベントの引数（対象座標の位置）。</summary>
/// <remarks>
/// ルーペ中心の更新通知（<see cref="AreaSelectorControl.LoupePositionMoved"/>）のイベント引数。<br/>
/// 内包コントロール（MarqueeControl）の型（MarqueePointEventArgs）に依存しない独自型とし、<br/>
/// ホストは AreaSelectorControl の公開 API のみで利用できる（公開型のカプセル化）。
/// </remarks>
/// <param name="position">ルーペ中心（対象座標）。</param>
/// <remarks>
/// <b>record ではなく class</b>: イベント引数は <see cref="EventArgs"/> 派生にする（CA1711・CA1003。<br/>
/// C# の <c>record</c> は <see cref="EventArgs"/> を継承できないため class とする）。
/// </remarks>
public sealed class LoupePositionEventArgs(EsPoint position) : EventArgs
{
    /// <summary>ルーペ中心（対象座標）を取得する。</summary>
    /// <value>ドラッグ中のポインター位置。</value>
    public EsPoint Position { get; } = position;
}
