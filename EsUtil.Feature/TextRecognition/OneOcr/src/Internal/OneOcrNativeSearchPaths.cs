using System.Runtime.InteropServices;

// oneocr.dll は Snipping Tool のインストール先から絶対パスで読み込む（NativeLibrary.SetDllImportResolver）。
// 既定の探索は安全な場所だけに限り、カレント ディレクトリから意図しない DLL を読み込まないようにする。
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]