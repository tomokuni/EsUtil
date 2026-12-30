using System.Runtime.ExceptionServices;
using EsUtil.Platform.Core;
using Xunit;

namespace EsUtil.Feature.TextRecognition.WinForms.Tests;

/// <summary>WinForms UI 操作テストで共有するヘルパー。</summary>
internal static class TestHelper
{
    /// <summary>実 OS の状態を変えるテストを有効にする環境変数。</summary>
    internal const string RealOsStateVariable = "ESUTIL_REAL_OS_TESTS";

    /// <summary>実 OS の状態を変えるテストであることを宣言し、無効なら読み飛ばす。</summary>
    /// <param name="action">状態を変える操作。</param>
    internal static void SkipUnlessRealOsState(string action)
        => Assert.SkipUnless(
            Environment.GetEnvironmentVariable(RealOsStateVariable) == "1"
            || string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase),
            $"{action}ため既定では実行しない。CI か {RealOsStateVariable}=1 のときだけ実行する");

    /// <summary>WinForms とクリップボードが必要な処理を STA スレッドで実行する。</summary>
    /// <param name="action">実行する処理。</param>
    internal static void RunSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception) when (EsErrors.IsRecoverable(exception))
            {
                // テスト境界で回復可能な例外をスレッド外へ伝播するため保持する。
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
