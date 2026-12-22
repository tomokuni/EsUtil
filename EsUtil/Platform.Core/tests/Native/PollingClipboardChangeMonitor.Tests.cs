using EsUtil.Platform.Core.Native;
using EsUtil.Platform.Core.Native.Win;
using Xunit;

namespace EsUtil.Platform.Core.Tests.Native;

/// <summary><see cref="PollingClipboardChangeMonitor"/> の変更通知を検証します。</summary>
public sealed class PollingClipboardChangeMonitorTests
{
    /// <summary>シーケンス番号が変化した場合だけ変更を通知します。</summary>
    [Fact]
    internal void Poll_シーケンス番号が変化した場合だけ通知する()
    {
        var clipboard = new StubClipboardService();
        using var monitor = new PollingClipboardChangeMonitor(clipboard, TimeSpan.FromHours(1));
        var count = 0;
        monitor.Changed += (_, _) => count++;

        monitor.Poll();
        Assert.Equal(0, count);

        clipboard.Sequence = 2;
        monitor.Poll();
        monitor.Poll();

        Assert.Equal(1, count);
    }

    /// <summary>テスト用のクリップボード。</summary>
    private sealed class StubClipboardService : IClipboardService
    {
        public uint Sequence { get; set; }

        public uint SequenceNumber => Sequence;

        public bool TryReadDib(uint format, Action<IntPtr> read)
        {
            _ = format;
            _ = read;
            return false;
        }

        public bool TryReadText(out string? text)
        {
            text = null;
            return false;
        }

        public bool TryWriteText(string text)
        {
            _ = text;
            return true;
        }
    }
}
