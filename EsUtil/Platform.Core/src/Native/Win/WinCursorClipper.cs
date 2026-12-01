using EsUtil.Platform.Core.Geometry;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>Windows の <see cref="ICursorClipper"/> の実装（<c>ClipCursor</c>）。</summary>
/// <remarks>
/// <b>Win32 の宣言は CsWin32 が生成する</b>（<c>src/NativeMethods.txt</c>）。<br/>
/// <b>解除は <c>ClipCursor(null)</c></b>: 閉じ込める前の状態へ戻す（他のアプリが設定していた場合も OS が戻す）。<br/>
/// <b>失敗しても例外にしない</b>: ポインターを閉じ込められない環境でも選択は続けられる（結果だけを返す）。
/// </remarks>
public sealed class WinCursorClipper : ICursorClipper
{
    /// <inheritdoc />
    public IDisposable Clip(EsRectInt screenRect)
    {
        if (screenRect.Width <= 0 || screenRect.Height <= 0)
        {
            return EmptyScope.Instance;
        }

        unsafe
        {
            var rect = new RECT
            {
                left = screenRect.X,
                top = screenRect.Y,
                right = screenRect.Right,
                bottom = screenRect.Bottom,
            };

            // 閉じ込められない環境（リモート セッション等）でも選択を止めない（戻り値は見ない）
            _ = PInvoke.ClipCursor(&rect);
        }

        return new Scope();
    }

    /// <summary>閉じ込めを解除するスコープ。</summary>
    private sealed class Scope : IDisposable
    {
        /// <summary>解除済みかどうか。</summary>
        private bool _disposed;

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            unsafe
            {
                _ = PInvoke.ClipCursor(null);
            }
        }
    }

    /// <summary>何もしないスコープ（範囲が不正な場合）。</summary>
    private sealed class EmptyScope : IDisposable
    {
        /// <summary>共有のインスタンス。</summary>
        internal static EmptyScope Instance { get; } = new();

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}