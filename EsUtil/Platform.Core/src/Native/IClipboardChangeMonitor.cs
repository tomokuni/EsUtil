namespace EsUtil.Platform.Core.Native;

/// <summary>クリップボードの内容変更を監視する抽象です。</summary>
public interface IClipboardChangeMonitor : IDisposable
{
    /// <summary>クリップボードの内容が変化したときに発火します。</summary>
    event EventHandler? Changed;
}
