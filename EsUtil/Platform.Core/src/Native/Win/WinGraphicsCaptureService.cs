using System.ComponentModel;
using System.Runtime.InteropServices;
using EsUtil.Platform.Core.Capture;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Win32;
using Windows.Win32.Graphics.Gdi;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>Windows.Graphics.Capture（WGC）で画面をキャプチャする <see cref="ICaptureService"/> の実装。</summary>
/// <remarks>
/// <b>GDI との違い</b>: GDI の <c>BitBlt</c> は画面へ描かれた結果をコピーするため、他のウィンドウに隠れた領域は写らない。
/// WGC は合成前の内容を取得できるため、<b>隠れていない状態の画面</b>を撮れる。
/// HDR の色空間にも追従する。<br/>
/// <br/>
/// <b>必ず GDI へ退避できる</b>: WGC は GPU とセッションに依存するため、失敗する状況（リモート セッション・
/// 保護コンテンツ・複数モニターに跨る領域）がある。 本クラスは<b>撮影できないと判断したときは GDI の実装へ委譲</b>する
/// （利用者の操作を失敗させない）。<br/>
/// <br/>
/// <b>カーソルと枠は OS が対応していれば設定できる</b>: <c>IsCursorCaptureEnabled</c>（Windows 10 2004 / ビルド 19041）と
/// <c>IsBorderRequired</c>（Windows 11 / ビルド 22000）は<b>対象フレームワーク（17763）の射影に無い</b>ため、
/// 内部インターフェース（<c>IGraphicsCaptureSession2</c> / <c>IGraphicsCaptureSession3</c>）を IID で問い合わせて設定する。<br/>
/// <br/>
/// <b>カーソルを写さない設定を満たせない環境は GDI へ委譲する</b>（ビルド 19041 未満。 GDI はカーソルを合成しない）。<br/>
/// <b>枠を消す設定を満たせない環境でも WGC を使う</b>（枠が写るだけで撮影自体は成立する）。<br/>
/// <br/>
/// <b>Direct3D の宣言だけは CsWin32 を使わない</b>: <c>d3d11.dll</c> は Win32 メタデータに含まれないため、
/// 本クラスが <c>[LibraryImport]</c> で宣言する（[`.github/ビルド設定規約.md`](../../../../.github/ビルド設定規約.md) §7 の例外）。
/// <br/>
/// <b>所有する状態</b>: フォールバック回数はインスタンス固有で、D3Dデバイス・コンテキスト・ステージングテクスチャはクラス内で共有する。
/// ステージング テクスチャは寸法が変わるときに交換し、プロセス終了時に共有の D3D デバイス・コンテキストと一緒に解放する。
/// </remarks>
public sealed unsafe partial class WinGraphicsCaptureService(bool includeCursor = true, bool hideBorder = true) : ICaptureService
{
    /// <summary><c>ID3D11Texture2D</c> の IID（撮影フレームの表面をテクスチャとして読む）。</summary>
    private static readonly Guid s_iidTexture2D = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c");

    /// <summary><c>IDirect3DDxgiInterfaceAccess</c> の IID（表面からテクスチャを取得する入り口）。</summary>
    private static readonly Guid s_iidDxgiInterfaceAccess = new("a9b3d012-3df2-4ee3-b8d1-8695f457d3c1");

    /// <summary><c>IDXGIDevice</c> の IID（D3D11 のデバイスから WinRT のデバイスを作る）。</summary>
    private static readonly Guid s_iidDxgiDevice = new("54ec77fa-1377-44e6-8c32-88fd5f44c84c");

    /// <summary><c>IGraphicsCaptureItemInterop</c> の IID（ファクトリからモニター・ウィンドウの項目を作る）。</summary>
    private static readonly Guid s_iidCaptureItemInterop = new("3628e81b-3cac-4c60-b7f4-23ce0e0c3356");

    /// <summary><c>IGraphicsCaptureSession2</c> の IID（撮影へカーソルを含めるかを切り替える）。</summary>
    private static readonly Guid s_iidCaptureSession2 = new("2C39AE40-7D2E-5044-804E-8B6799D4CF9E");

    /// <summary><c>IGraphicsCaptureSession3</c> の IID（撮影中の枠を消す）。</summary>
    private static readonly Guid s_iidCaptureSession3 = new("F2CDD966-22AE-5EA1-9596-3A289344C3BE");

    /// <summary>プロパティへ書き込む vtable 位置（<c>IInspectable</c> の 6 メンバーと getter の次）。</summary>
    private const int PropertyPutIndex = 7;

    /// <summary><c>IDirect3DDxgiInterfaceAccess::GetInterface</c> の vtable 位置。</summary>
    private const int GetInterfaceIndex = 3;

    /// <summary><c>ID3D11Device::CreateTexture2D</c> の vtable 位置。</summary>
    private const int CreateTexture2DIndex = 5;

    /// <summary><c>ID3D11DeviceContext::Map</c> の vtable 位置。</summary>
    private const int MapIndex = 14;

    /// <summary><c>ID3D11DeviceContext::Unmap</c> の vtable 位置。</summary>
    private const int UnmapIndex = 15;

    /// <summary><c>ID3D11DeviceContext::CopyResource</c> の vtable 位置。</summary>
    private const int CopyResourceIndex = 47;

    /// <summary>1 枚の取得で待つ最大時間。</summary>
    private const int FrameTimeoutMilliseconds = 2000;

    /// <summary>GDI へ委譲した回数。</summary>
    private int _fallbackCount;
    /// <summary>共有する Direct3D のデバイスの排他。</summary>
    private static readonly Lock s_deviceLock = new();

    /// <summary>共有する Direct3D のデバイス。</summary>
    private static IntPtr s_device;

    /// <summary>共有する Direct3D のデバイス コンテキスト。</summary>
    private static IntPtr s_context;

    /// <summary>共有する WinRT のデバイス（WGC が要求する型）。</summary>
    private static IDirect3DDevice? s_winrtDevice;

    /// <summary>ステージング テクスチャの取得と交換を直列化するロック。</summary>
    private static readonly Lock s_stagingTextureLock = new();

    /// <summary>現在保持するステージング テクスチャ。</summary>
    private static IntPtr s_stagingTexture;

    /// <summary>現在保持するステージング テクスチャの幅。</summary>
    private static int s_stagingWidth;

    /// <summary>現在保持するステージング テクスチャの高さ。</summary>
    private static int s_stagingHeight;

    /// <summary>撮影できないときに委譲する GDI の実装。</summary>
    private readonly WinCaptureService _fallback = new();

    static WinGraphicsCaptureService()
    {
        var processExitHandler = new EventHandler(static (_, _) => ReleaseSharedResources());
        AppDomain.CurrentDomain.ProcessExit += processExitHandler;
        AppDomain.CurrentDomain.DomainUnload += processExitHandler;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// 指定領域を包含するモニターが 1 つに定まるときだけ WGC を使う（複数モニターに跨る領域は
    /// モニター単位でしか撮れないため GDI へ委譲する）。
    /// </remarks>
    public EsBitmap CaptureArea(EsRectInt bounds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bounds.Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bounds.Height);

        // 対応の判定（OS の版と API の実在）は WindowsGraphicsCaptureSupport が単一所有する
        if (!WindowsGraphicsCaptureSupport.IsDisplayCaptureSupported)
        {
            return CaptureWithFallback(bounds);
        }

        // カーソルを写さない設定を満たせない環境（Windows 10 バージョン 2004（ビルド 19041）未満）は、
        // カーソルを合成しない GDI で撮る（設定を無視して写すことになるため）。
        // **枠を消す設定は撮影を止める理由にしない**: 消せない環境では枠が写るだけで撮影は成立する
        if (!includeCursor && !WindowsGraphicsCaptureSupport.IsCursorCaptureSupported)
        {
            return CaptureWithFallback(bounds);
        }

        try
        {
            if (TryCaptureMonitor(bounds, includeCursor, hideBorder, out var captured) && captured is not null)
            {
                return captured;
            }
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // WGC の失敗は利用者の操作を止めない（GDI で取り直す）。
            // 失敗したことは FallbackCount で外から判別できる（記録は呼び出し側の層が行う）
        }

        return CaptureWithFallback(bounds);
    }

    /// <summary>撮影を GDI で行い、委譲したことを数える。</summary>
    /// <param name="bounds">撮影する領域（画面物理座標）。</param>
    /// <returns>GDI で撮影した画像。</returns>
    /// <remarks>本層はログを出力しないため、委譲の有無は <see cref="FallbackCount"/> で呼び出し側へ伝える。</remarks>
    private EsBitmap CaptureWithFallback(EsRectInt bounds)
    {
        _ = Interlocked.Increment(ref _fallbackCount);
        return _fallback.CaptureArea(bounds);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// <b>モニター単位で撮って合成する</b>: WGC はモニター単位でしか撮れないため、モニターごとに
    /// <see cref="CaptureArea"/> で撮り、<see cref="VirtualScreenComposition"/> が 1 枚へ貼り付ける。
    /// そのため<b>仮想スクリーンでも WGC が使える</b>（複数モニターに跨っていても、モニターごとなら 1 つに収まる）。
    /// カーソルを写さない設定では各モニターを GDI で撮る（<see cref="CaptureArea"/> と同じ判定）。
    /// </remarks>
    public EsBitmap? CaptureVirtualScreen(out EsPointInt origin)
        => VirtualScreenComposition.Compose(WinVirtualScreen.Monitors, CaptureArea, out origin);

    /// <summary>GDI へ委譲した回数を取得する。</summary>
    /// <value>このインスタンスが GDI で撮影した回数（0 なら WGC だけで撮れている）。</value>
    /// <remarks>
    /// <b>診断のために公開する</b>: 撮影方式に WGC を選んでも、環境や領域によって GDI へ委譲することがある。
    /// 本層はログを出力しないため（[`.github/ログ規約.md`](../../../../.github/ログ規約.md) §6）、
    /// 委譲の有無は呼び出し側が本値で判別し、ログへ残す。<br/>
    /// 値を 0 に戻す手段は用意しない（起動からの累計として読む）。
    /// </remarks>
    public int FallbackCount => Volatile.Read(ref _fallbackCount);

    /// <summary>指定領域を包含するモニターを WGC で撮り、領域へ切り出す。</summary>
    /// <param name="bounds">撮影する領域（画面物理座標）。</param>
    /// <param name="includeCursor">撮影にカーソルを含めるか。</param>
    /// <param name="hideBorder">撮影中の枠を消すか。</param>
    /// <param name="result">切り出した画像。 撮影できない場合は null。</param>
    /// <returns>WGC で撮影できた場合は true。</returns>
    private static bool TryCaptureMonitor(EsRectInt bounds, bool includeCursor, bool hideBorder, out EsBitmap? result)
    {
        result = null;

        var monitor = PInvoke.MonitorFromPoint(
            new System.Drawing.Point(bounds.X + 1, bounds.Y + 1), MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
        if (monitor.IsNull)
        {
            return false;
        }

        var info = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
        if (!PInvoke.GetMonitorInfo(monitor, ref info))
        {
            return false;
        }

        var monitorBounds = new EsRectInt(
            info.rcMonitor.left, info.rcMonitor.top,
            info.rcMonitor.right - info.rcMonitor.left,
            info.rcMonitor.bottom - info.rcMonitor.top);

        // モニターの外へはみ出す領域は WGC では撮れない（モニター単位のため）。 GDI に任せる
        if (!Contains(monitorBounds, bounds))
        {
            return false;
        }

        using var full = CaptureMonitorImage(monitor, monitorBounds, includeCursor, hideBorder);
        if (full is null)
        {
            return false;
        }

        result = Crop(full, new EsRectInt(bounds.X - monitorBounds.X, bounds.Y - monitorBounds.Y, bounds.Width, bounds.Height));
        return true;
    }

    /// <summary>破棄できる場合だけ破棄する。</summary>
    /// <param name="value">破棄するオブジェクト。</param>
    /// <remarks>ヘルパーへ切り出すのは、生成前の例外経路（null のまま）を解析器へ正しく伝えるため。</remarks>
    private static void DisposeIfNotNull(IDisposable? value) => value?.Dispose();

    /// <summary>モニターの矩形が指定領域を完全に含むかを返す。</summary>
    /// <param name="outer">モニターの矩形。</param>
    /// <param name="inner">撮影する領域。</param>
    /// <returns>含む場合は true。</returns>
    private static bool Contains(EsRectInt outer, EsRectInt inner)
        => inner.X >= outer.X && inner.Y >= outer.Y
            && inner.X + inner.Width <= outer.X + outer.Width
            && inner.Y + inner.Height <= outer.Y + outer.Height;

    /// <summary>モニターを 1 枚撮り、コアの画像として返す。</summary>
    /// <param name="monitor">撮影するモニター。</param>
    /// <param name="monitorBounds">モニターの矩形（画像の大きさ）。</param>
    /// <param name="includeCursor">撮影にカーソルを含めるか。</param>
    /// <param name="hideBorder">撮影中の枠を消すか。</param>
    /// <returns>撮影した画像。 撮影できない場合は null。</returns>
    /// <exception cref="Win32Exception">Direct3D の初期化またはフレームの取得に失敗した場合。</exception>
    private static EsBitmap? CaptureMonitorImage(HMONITOR monitor, EsRectInt monitorBounds, bool includeCursor, bool hideBorder)
    {
        Direct3D11CaptureFramePool? framePool = null;
        GraphicsCaptureSession? session = null;
        try
        {
            var winrtDevice = GetSharedDevice();
            var item = CreateItem(monitor);

            framePool = Direct3D11CaptureFramePool.CreateFreeThreaded(
                winrtDevice,
                DirectXPixelFormat.B8G8R8A8UIntNormalized,
                2,
                new Windows.Graphics.SizeInt32 { Width = monitorBounds.Width, Height = monitorBounds.Height });

            session = framePool.CreateCaptureSession(item);
            // 撮影を始める前に設定する（開始後の変更は反映されない）
            ApplySessionSettings(session, includeCursor, hideBorder);
            session.StartCapture();

            var frame = TryGetFrame(framePool);
            if (frame is null)
            {
                return null;
            }

            using (frame)
            {
                return CopyFrame(frame, monitorBounds);
            }
        }
        finally
        {
            DisposeIfNotNull(session);
            DisposeIfNotNull(framePool);
        }
    }

    /// <summary>フレームが届くまで待つ。</summary>
    /// <param name="framePool">フレーム プール。</param>
    /// <returns>届いたフレーム。 待ち時間を超えた場合は null。</returns>
    /// <remarks>
    /// <b>イベントは 1 回で解除する</b>: 同じフレームを 2 回処理しないよう、最初の 1 枚で購読を外す
    /// （解除しないと次の撮影で古いフレームを受け取る）。
    /// </remarks>
    private static Direct3D11CaptureFrame? TryGetFrame(Direct3D11CaptureFramePool framePool)
    {
        using var arrived = new ManualResetEventSlim(false);
        Direct3D11CaptureFrame? received = null;

        void OnFrameArrived(Direct3D11CaptureFramePool sender, object args)
        {
            received ??= sender.TryGetNextFrame();
            arrived.Set();
        }

        framePool.FrameArrived += OnFrameArrived;
        try
        {
            return arrived.Wait(FrameTimeoutMilliseconds) ? received : null;
        }
        finally
        {
            framePool.FrameArrived -= OnFrameArrived;
        }
    }

    /// <summary>撮影フレームをコアの画像へコピーする（GPU の表面 → ステージング テクスチャ → CPU）。</summary>
    /// <param name="frame">撮影フレーム。</param>
    /// <param name="monitorBounds">モニターの矩形（画像の大きさ）。</param>
    /// <returns>コピーした画像。</returns>
    /// <exception cref="Win32Exception">テクスチャの作成または読み戻しに失敗した場合。</exception>
    /// <remarks>
    /// <b>GPU の表面は直接読めない</b>: CPU から読める形式（<c>D3D11_USAGE_STAGING</c>）のテクスチャへ
    /// <c>CopyResource</c> し、<c>Map</c> で読み取る。 行の幅（<c>RowPitch</c>）は画像の幅と一致しないことがあるため、
    /// 行ごとにコピーする。
    /// </remarks>
    /// <remarks>
    /// <b>表面からテクスチャへは 2 段で問い合わせる</b>: 射影された表面は <c>ID3D11Texture2D</c> を直接備えず、
    /// <c>IDirect3DDxgiInterfaceAccess</c> を通して取得する。 マネージド側のラッパー（CCW）からはどちらの問い合わせも
    /// 失敗するため、射影されたオブジェクトのネイティブの IUnknown（<see cref="WinRT.IWinRTObject"/>）を使う。
    /// </remarks>
    private static EsBitmap CopyFrame(Direct3D11CaptureFrame frame, EsRectInt monitorBounds)
    {
        var surface = frame.Surface;
        // ThisPtr は借用（参照カウントを増やさない）ため、解放しない
        var native = ((WinRT.IWinRTObject)surface).NativeObject.ThisPtr;
        var hr = Marshal.QueryInterface(native, in s_iidDxgiInterfaceAccess, out var access);
        if (hr < 0)
        {
            throw new Win32Exception(hr, "撮影した表面を DXGI のインターフェースとして取得できませんでした。");
        }

        var texture = IntPtr.Zero;
        try
        {
            var getInterface = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)(*(IntPtr**)access)[GetInterfaceIndex];
            var iidTexture = s_iidTexture2D;
            hr = getInterface(access, &iidTexture, &texture);
            if (hr < 0)
            {
                throw new Win32Exception(hr, "撮影した表面をテクスチャとして取得できませんでした。");
            }

            lock (s_stagingTextureLock)
            {
                var staging = ResolveStagingTexture(monitorBounds.Width, monitorBounds.Height);
                CopyResource(staging, texture);

                var target = EsBitmap.Create(monitorBounds.Width, monitorBounds.Height);
                if (!MapAndCopy(staging, target))
                {
                    target.Dispose();
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "撮影した画像を読み出せませんでした。");
                }

                return target;
            }
        }
        finally
        {
            if (texture != IntPtr.Zero)
            {
                Marshal.Release(texture);
            }

            Marshal.Release(access);
        }
    }

    /// <summary>CPU から読めるステージング テクスチャを作る。</summary>
    /// <param name="width">幅。</param>
    /// <param name="height">高さ。</param>
    /// <returns>作成したテクスチャ。</returns>
    /// <exception cref="Win32Exception">作成に失敗した場合。</exception>
    private static IntPtr CreateStagingTexture(int width, int height)
    {
        var description = new Texture2DDescription
        {
            Width = (uint)width,
            Height = (uint)height,
            MipLevels = 1,
            ArraySize = 1,
            Format = FormatBgra8,
            SampleCount = 1,
            SampleQuality = 0,
            Usage = UsageStaging,
            BindFlags = 0,
            CpuAccessFlags = CpuAccessRead,
            MiscFlags = 0,
        };

        var device = GetSharedDeviceHandle();
        var vtable = *(IntPtr**)device;
        var create = (delegate* unmanaged[Stdcall]<IntPtr, Texture2DDescription*, IntPtr, IntPtr*, int>)vtable[CreateTexture2DIndex];
        IntPtr texture;
        var hr = create(device, &description, IntPtr.Zero, &texture);
        if (hr < 0 || texture == IntPtr.Zero)
        {
            throw new Win32Exception(hr, "読み戻し用のテクスチャを作成できませんでした。");
        }

        return texture;
    }

    /// <summary>テクスチャの内容を別のテクスチャへコピーする。</summary>
    /// <param name="destination">コピー先。</param>
    /// <param name="source">コピー元。</param>
    private static void CopyResource(IntPtr destination, IntPtr source)
    {
        var context = GetSharedContextHandle();
        var vtable = *(IntPtr**)context;
        var copy = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, void>)vtable[CopyResourceIndex];
        copy(context, destination, source);
    }

    /// <summary>指定の寸法でステージング テクスチャを取得する。</summary>
    /// <param name="width">幅。</param>
    /// <param name="height">高さ。</param>
    /// <returns>寸法に対応するステージング テクスチャ。</returns>
    /// <remarks><see cref="s_stagingTextureLock"/> を保持した状態で呼ぶ。</remarks>
    private static IntPtr ResolveStagingTexture(int width, int height)
    {
        if (s_stagingTexture != IntPtr.Zero
            && s_stagingWidth == width
            && s_stagingHeight == height)
        {
            return s_stagingTexture;
        }

        var next = CreateStagingTexture(width, height);
        var previous = s_stagingTexture;
        s_stagingTexture = next;
        s_stagingWidth = width;
        s_stagingHeight = height;
        if (previous != IntPtr.Zero)
        {
            Marshal.Release(previous);
        }

        return next;
    }

    /// <summary>現在保持する共有キャプチャ資源を解放する。</summary>
    internal static void ReleaseSharedResources()
    {
        lock (s_stagingTextureLock)
        {
            if (s_stagingTexture != IntPtr.Zero)
            {
                var staging = s_stagingTexture;
                s_stagingTexture = IntPtr.Zero;
                s_stagingWidth = 0;
                s_stagingHeight = 0;
                Marshal.Release(staging);
            }
        }

        lock (s_deviceLock)
        {
            var winrtDevice = s_winrtDevice;
            s_winrtDevice = null;
            winrtDevice?.Dispose();

            if (s_context != IntPtr.Zero)
            {
                var context = s_context;
                s_context = IntPtr.Zero;
                Marshal.Release(context);
            }

            if (s_device != IntPtr.Zero)
            {
                var device = s_device;
                s_device = IntPtr.Zero;
                Marshal.Release(device);
            }
        }
    }

    /// <summary>ステージング テクスチャを読み取り、コアの画像へ写す。</summary>
    /// <param name="texture">ステージング テクスチャ。</param>
    /// <param name="target">コピー先の画像。</param>
    /// <returns>成功した場合は true。</returns>
    /// <remarks>
    /// <b>行の幅を尊重する</b>: <c>RowPitch</c> は 256 バイト境界へ揃えられるため、画像の幅 × 4 バイトとは一致しない。
    /// 行ごとにコピーし、アルファを不透明へ揃える（撮影した画面はアルファを持たない）。
    /// BGRA の並びはコアの画像と同じである。
    /// </remarks>
    private static bool MapAndCopy(IntPtr texture, EsBitmap target)
    {
        var context = GetSharedContextHandle();
        var vtable = *(IntPtr**)context;
        var map = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, uint, MappedSubresource*, int>)vtable[MapIndex];
        var unmap = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, void>)vtable[UnmapIndex];

        MappedSubresource mapped;
        var hr = map(context, texture, 0, MapRead, 0, &mapped);
        if (hr < 0 || mapped.Data is null)
        {
            return false;
        }

        try
        {
            var destination = target.Pixels;
            var rowBytes = target.Width * EsReadOnlyBitmap.BytesPerPixel;
            if (rowBytes > (int)mapped.RowPitch)
            {
                return false;
            }

            for (var row = 0; row < target.Height; row++)
            {
                var source = new ReadOnlySpan<byte>(
                    (byte*)mapped.Data + (row * (int)mapped.RowPitch), rowBytes);
                var offset = row * rowBytes;
                source.CopyTo(destination.Slice(offset, rowBytes));

                for (var alpha = offset + EsReadOnlyBitmap.BytesPerPixel - 1;
                    alpha < offset + rowBytes;
                    alpha += EsReadOnlyBitmap.BytesPerPixel)
                {
                    destination[alpha] = byte.MaxValue;
                }
            }

            return true;
        }
        finally
        {
            unmap(context, texture, 0);
        }
    }

    /// <summary>撮影した画像から指定の矩形を切り出す。</summary>
    /// <param name="source">切り出し元の画像。</param>
    /// <param name="region">切り出す矩形（元の画像の座標）。</param>
    /// <returns>切り出した画像。</returns>
    /// <remarks>切り出し元は呼び出し側が破棄する（本メソッドは新しい画像を返す）。</remarks>
    private static EsBitmap Crop(EsBitmap source, EsRectInt region)
    {
        var target = EsBitmap.Create(region.Width, region.Height);
        try
        {
            var sourcePixels = source.Pixels;
            var targetPixels = target.Pixels;
            var sourceStride = source.Width * EsReadOnlyBitmap.BytesPerPixel;
            var targetStride = target.Width * EsReadOnlyBitmap.BytesPerPixel;

            for (var row = 0; row < region.Height; row++)
            {
                var offset = ((region.Y + row) * sourceStride) + (region.X * EsReadOnlyBitmap.BytesPerPixel);
                sourcePixels.Slice(offset, targetStride).CopyTo(targetPixels.Slice(row * targetStride, targetStride));
            }

            return target;
        }
        catch
        {
            // 切り出しに失敗したら途中まで確保した画像を解放して呼び出し元へ伝える
            // （本層はログを出力しないため、記録は呼び出し側の層が行う）
            target.Dispose();
            throw;
        }
    }

    /// <summary>共有する WinRT の Direct3D デバイスを取得する（無ければ作る）。</summary>
    /// <returns>WinRT のデバイス。</returns>
    /// <exception cref="Win32Exception">作成に失敗した場合。</exception>
    /// <remarks>D3D11 のデバイスは <c>SINGLETHREADED</c> を付けないためスレッドセーフであり、撮影スレッドをまたいで共有できる。</remarks>
    private static IDirect3DDevice GetSharedDevice()
    {
        lock (s_deviceLock)
        {
            if (s_winrtDevice is null)
            {
                s_device = CreateD3D11Device(out s_context);
                s_winrtDevice = CreateWinRTDevice(s_device);
            }

            return s_winrtDevice;
        }
    }

    /// <summary>共有する D3D11 のデバイスを取得する。</summary>
    /// <returns>デバイス。</returns>
    private static IntPtr GetSharedDeviceHandle()
    {
        lock (s_deviceLock)
        {
            if (s_device == IntPtr.Zero)
            {
                s_device = CreateD3D11Device(out s_context);
                s_winrtDevice = CreateWinRTDevice(s_device);
            }

            return s_device;
        }
    }

    /// <summary>共有する D3D11 のデバイス コンテキストを取得する。</summary>
    /// <returns>デバイス コンテキスト。</returns>
    private static IntPtr GetSharedContextHandle()
    {
        _ = GetSharedDeviceHandle();
        return s_context;
    }
    /// <summary>D3D11 のデバイスとコンテキストを作る。</summary>
    /// <param name="context">作成したデバイス コンテキスト。</param>
    /// <returns>作成したデバイス。</returns>
    /// <exception cref="Win32Exception">作成に失敗した場合。</exception>
    /// <remarks>ハードウェア（GPU）を要求する。 失敗した場合は呼び出し側が GDI へ退避する。</remarks>
    private static IntPtr CreateD3D11Device(out IntPtr context)
    {
        var hr = D3D11CreateDevice(
            IntPtr.Zero, DriverTypeHardware, IntPtr.Zero, 0, IntPtr.Zero, 0, 7,
            out var device, out _, out context);
        if (hr < 0 || device == IntPtr.Zero)
        {
            throw new Win32Exception(hr, "Direct3D のデバイスを作成できませんでした。");
        }

        return device;
    }

    /// <summary>D3D11 のデバイスから WinRT の <see cref="IDirect3DDevice"/> を作る。</summary>
    /// <param name="device">D3D11 のデバイス。</param>
    /// <returns>WinRT のデバイス。</returns>
    /// <exception cref="Win32Exception">作成に失敗した場合。</exception>
    private static IDirect3DDevice CreateWinRTDevice(IntPtr device)
    {
        var hr = Marshal.QueryInterface(device, in s_iidDxgiDevice, out var dxgi);
        if (hr < 0)
        {
            throw new Win32Exception(hr, "Direct3D のデバイスを DXGI として取得できませんでした。");
        }

        try
        {
            hr = CreateDirect3D11DeviceFromDXGIDevice(dxgi, out var inspectable);
            if (hr < 0 || inspectable == IntPtr.Zero)
            {
                throw new Win32Exception(hr, "WinRT の Direct3D デバイスを作成できませんでした。");
            }

            try
            {
                return WinRT.MarshalInspectable<IDirect3DDevice>.FromAbi(inspectable);
            }
            finally
            {
                Marshal.Release(inspectable);
            }
        }
        finally
        {
            Marshal.Release(dxgi);
        }
    }

    /// <summary>撮影の設定（カーソル・枠）をセッションへ適用する。</summary>
    /// <param name="session">撮影セッション。</param>
    /// <param name="includeCursor">撮影にカーソルを含めるか。</param>
    /// <param name="hideBorder">撮影中の枠を消すか。</param>
    /// <remarks>
    /// <b>射影に無いプロパティを COM で呼ぶ理由</b>: <c>IsCursorCaptureEnabled</c>（ビルド 19041）と
    /// <c>IsBorderRequired</c>（ビルド 22000）は<b>本パッケージの射影（17763）に無い</b>ため、そのままでは呼べない。
    /// 射影を上げると利用側のプロジェクトも同じ射影を要求するため、内部インターフェースの IID を問い合わせて
    /// <b>vtable を直接呼ぶ</b>（<c>IGraphicsCaptureItemInterop</c> と同じ手段）。 使えない環境では何もしない
    /// （判定は <see cref="WindowsGraphicsCaptureSupport"/> が単一所有する）。<br/>
    /// 設定できないことは撮影の失敗にしない（枠は写るだけで撮影は成立する）。
    /// </remarks>
    private static void ApplySessionSettings(GraphicsCaptureSession session, bool includeCursor, bool hideBorder)
    {
        if (!includeCursor && WindowsGraphicsCaptureSupport.IsCursorCaptureSupported)
        {
            SetSessionProperty(session, s_iidCaptureSession2, value: false);
        }

        if (hideBorder && WindowsGraphicsCaptureSupport.IsBorderControlSupported)
        {
            SetSessionProperty(session, s_iidCaptureSession3, value: false);
        }
    }

    /// <summary>撮影セッションの真偽値プロパティへ書き込む。</summary>
    /// <param name="session">撮影セッション。</param>
    /// <param name="iid">プロパティを持つ内部インターフェースの IID。</param>
    /// <param name="value">書き込む値。</param>
    /// <remarks>問い合わせに失敗した場合は何もしない（設定できないだけで撮影は成立する）。 取得したインターフェースは解放する。</remarks>
    private static unsafe void SetSessionProperty(GraphicsCaptureSession session, in Guid iid, bool value)
    {
        // ThisPtr は借用（参照カウントを増やさない）ため、解放しない
        var native = ((WinRT.IWinRTObject)session).NativeObject.ThisPtr;
        if (Marshal.QueryInterface(native, in iid, out var target) < 0)
        {
            return;
        }

        try
        {
            var put = (delegate* unmanaged[Stdcall]<IntPtr, byte, int>)(*(IntPtr**)target)[PropertyPutIndex];
            _ = put(target, value ? (byte)1 : (byte)0);
        }
        finally
        {
            Marshal.Release(target);
        }
    }

    /// <summary>モニターの撮影項目を作る。</summary>
    /// <param name="monitor">撮影するモニター。</param>
    /// <returns>撮影項目。</returns>
    /// <exception cref="Win32Exception">作成に失敗した場合。</exception>
    /// <remarks>
    /// <c>GraphicsCaptureItem</c> のファクトリは公開されていないため、<c>IGraphicsCaptureItemInterop</c>
    /// （COM の内部インターフェース）を IID で問い合わせて使う。<br/>
    /// <b>ネイティブのファクトリを問い合わせる</b>: <c>MarshalInspectable&lt;object&gt;.FromManaged</c> は
    /// <b>マネージド側のラッパー（CCW）</b>を作るため、内部インターフェースの問い合わせが
    /// <c>E_NOINTERFACE</c> で失敗する。 <c>ActivationFactory.Get</c> が返す
    /// <see cref="WinRT.IObjectReference"/> の <c>ThisPtr</c>（ネイティブの IUnknown）から問い合わせる。
    /// </remarks>
    private static GraphicsCaptureItem CreateItem(HMONITOR monitor)
    {
        using var factory = WinRT.ActivationFactory.Get("Windows.Graphics.Capture.GraphicsCaptureItem");
        // ThisPtr は借用（参照カウントを増やさない）ため、解放しない
        var hr = Marshal.QueryInterface(factory.ThisPtr, in s_iidCaptureItemInterop, out var interop);
        if (hr < 0)
        {
            throw new Win32Exception(hr, "撮影項目のファクトリを取得できませんでした。");
        }

        try
        {
            var vtable = *(IntPtr**)interop;
            var createForMonitor = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, Guid*, IntPtr*, int>)vtable[4];
            var iidItem = new Guid("79c3f95b-31f7-4ec2-a464-632ef5d30760");
            IntPtr item;
            hr = createForMonitor(interop, (IntPtr)monitor.Value, &iidItem, &item);
            if (hr < 0 || item == IntPtr.Zero)
            {
                throw new Win32Exception(hr, "撮影項目を作成できませんでした。");
            }

            try
            {
                return WinRT.MarshalInspectable<GraphicsCaptureItem>.FromAbi(item);
            }
            finally
            {
                Marshal.Release(item);
            }
        }
        finally
        {
            Marshal.Release(interop);
        }
    }

    /// <summary>BGRA8 の画素形式（DXGI の値）。</summary>
    private const uint FormatBgra8 = 87;

    /// <summary>ステージング（CPU から読める）用途。</summary>
    private const uint UsageStaging = 3;

    /// <summary>CPU からの読み取りを許可する。</summary>
    private const uint CpuAccessRead = 0x20000;

    /// <summary>読み取り用のマップ。</summary>
    private const uint MapRead = 1;

    /// <summary>ハードウェア（GPU）のドライバー種別。</summary>
    private const int DriverTypeHardware = 1;

    /// <summary><c>D3D11_TEXTURE2D_DESC</c>（44 バイト）。</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Texture2DDescription
    {
        /// <summary>幅。</summary>
        public uint Width;

        /// <summary>高さ。</summary>
        public uint Height;

        /// <summary>ミップ レベルの数。</summary>
        public uint MipLevels;

        /// <summary>配列の要素数。</summary>
        public uint ArraySize;

        /// <summary>画素形式。</summary>
        public uint Format;

        /// <summary>マルチサンプルの数。</summary>
        public uint SampleCount;

        /// <summary>マルチサンプルの品質。</summary>
        public uint SampleQuality;

        /// <summary>用途。</summary>
        public uint Usage;

        /// <summary>バインド フラグ。</summary>
        public uint BindFlags;

        /// <summary>CPU アクセスのフラグ。</summary>
        public uint CpuAccessFlags;

        /// <summary>その他のフラグ。</summary>
        public uint MiscFlags;
    }

    /// <summary><c>D3D11_MAPPED_SUBRESOURCE</c>。</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MappedSubresource
    {
        /// <summary>データへのポインター。</summary>
        public void* Data;

        /// <summary>1 行のバイト数。</summary>
        public uint RowPitch;

        /// <summary>1 面のバイト数。</summary>
        public uint DepthPitch;
    }

    /// <summary><c>D3D11CreateDevice</c>（<c>d3d11.dll</c>）。</summary>
    /// <param name="adapter">アダプター（null で既定）。</param>
    /// <param name="driverType">ドライバーの種別。</param>
    /// <param name="software">ソフトウェア ラスタライザー。</param>
    /// <param name="flags">作成のフラグ。</param>
    /// <param name="featureLevels">要求する機能レベル。</param>
    /// <param name="featureLevelCount">機能レベルの数。</param>
    /// <param name="sdkVersion">SDK の版（7 固定）。</param>
    /// <param name="device">作成したデバイス。</param>
    /// <param name="featureLevel">選ばれた機能レベル。</param>
    /// <param name="context">作成したデバイス コンテキスト。</param>
    /// <returns>HRESULT。</returns>
    [LibraryImport("d3d11.dll")]
    private static partial int D3D11CreateDevice(
        IntPtr adapter, int driverType, IntPtr software, uint flags, IntPtr featureLevels, uint featureLevelCount,
        uint sdkVersion, out IntPtr device, out int featureLevel, out IntPtr context);

    /// <summary><c>CreateDirect3D11DeviceFromDXGIDevice</c>（<c>d3d11.dll</c>）。</summary>
    /// <param name="dxgiDevice">DXGI のデバイス。</param>
    /// <param name="graphicsDevice">WinRT のデバイス（<c>IInspectable</c>）。</param>
    /// <returns>HRESULT。</returns>
    [LibraryImport("d3d11.dll")]
    private static partial int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgiDevice, out IntPtr graphicsDevice);
}
