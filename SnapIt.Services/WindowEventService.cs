using SnapIt.Common;
using SnapIt.Common.Entities;
using SnapIt.Common.Graphics;

using SnapIt.Services.Contracts;

namespace SnapIt.Services;

public class WindowEventService : IWindowEventService
{
    private readonly ISettingService settingService;
    private readonly IWinApiService winApiService;
    private readonly IWindowsService windowsService;
    private nint hookHandle;
    private WinApiService.WinEventDelegate hookDelegate;
    private readonly Dictionary<nint, long> processedWindows;
    private readonly object lockObject = new();
    private const long WindowCacheTtlMs = 30_000;

    public bool IsInitialized { get; private set; }
    public bool IsMonitoring { get; private set; }

    public WindowEventService(
        ISettingService settingService,
        IWinApiService winApiService,
        IWindowsService windowsService)
    {
        this.settingService = settingService;
        this.winApiService = winApiService;
        this.windowsService = windowsService;
        this.processedWindows = new Dictionary<nint, long>();
    }

    public async Task InitializeAsync()
    {
        if (IsInitialized)
        {
            return;
        }

        await settingService.InitializeAsync();
        await winApiService.InitializeAsync();
        await windowsService.InitializeAsync();

        IsInitialized = true;
    }

    public void StartMonitoring()
    {
        if (!IsInitialized || IsMonitoring)
        {
            return;
        }

        if (!settingService.Settings.EnableAutomaticWindowCornering)
        {
            return;
        }

        hookDelegate = WinEventProc;

        hookHandle = WinApiService.SetWinEventHook(
            WinApiService.EVENT_OBJECT_SHOW,
            WinApiService.EVENT_OBJECT_SHOW,
            nint.Zero,
            hookDelegate,
            0,
            0,
            WinApiService.WINEVENT_OUTOFCONTEXT | WinApiService.WINEVENT_SKIPOWNPROCESS);

        if (hookHandle != nint.Zero)
        {
            IsMonitoring = true;
            Dev.Log("Window event monitoring started");
        }
        else
        {
            Dev.Log("Failed to start window event monitoring");
        }
    }

    public void StopMonitoring()
    {
        if (!IsMonitoring)
        {
            return;
        }

        if (hookHandle != nint.Zero)
        {
            WinApiService.UnhookWinEvent(hookHandle);
            hookHandle = nint.Zero;
            IsMonitoring = false;
            Dev.Log("Window event monitoring stopped");
        }

        lock (lockObject)
        {
            processedWindows.Clear();
        }
    }

    private void WinEventProc(nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        if (idObject != WinApiService.OBJID_WINDOW || hwnd == nint.Zero)
        {
            return;
        }

        if (eventType == WinApiService.EVENT_OBJECT_SHOW)
        {
            var now = Environment.TickCount64;
            lock (lockObject)
            {
                if (processedWindows.TryGetValue(hwnd, out var expiry) && now < expiry)
                {
                    return;
                }

                if (processedWindows.Count > 128)
                {
                    foreach (var kv in processedWindows.Where(k => now >= k.Value).Select(k => k.Key).ToList())
                    {
                        processedWindows.Remove(kv);
                    }
                }

                processedWindows[hwnd] = now + WindowCacheTtlMs;
            }

            _ = ProcessNewWindowAsync(hwnd);
        }
    }

    private async Task ProcessNewWindowAsync(nint hwnd)
    {
        try
        {
            await Task.Delay(100).ConfigureAwait(false);

            if (!PInvoke.User32.IsWindowVisible(hwnd))
            {
                return;
            }

            var chars = 256;
            var buff = new char[chars + 1];
            var length = PInvoke.User32.GetWindowText(hwnd, buff, chars);

            if (length == 0)
            {
                return;
            }

            var windowTitle = new string(buff, 0, length);

            if (string.IsNullOrWhiteSpace(windowTitle) || windowTitle.Equals("Program Manager"))
            {
                return;
            }

            if (windowsService.IsExcludedApplication(windowTitle, false))
            {
                Dev.Log($"Window excluded from cornering: {windowTitle}");
                return;
            }

            var activeWindow = new ActiveWindow
            {
                Handle = hwnd,
                Title = windowTitle
            };

            if (PInvoke.User32.GetWindowRect(hwnd, out PInvoke.RECT rct))
            {
                activeWindow.Boundry = new Rectangle(rct.left, rct.top, rct.right, rct.bottom);
            }

            if (activeWindow.Boundry.Equals(Rectangle.Empty))
            {
                return;
            }

            winApiService.SetWindowCornerPreference(activeWindow, DWM_WINDOW_CORNER_PREFERENCE.DWMWCP_DONOTROUND);
        }
        catch (Exception ex)
        {
            Dev.Log($"Error processing new window: {ex.Message}");
        }
    }

    public void Dispose()
    {
        StopMonitoring();
        IsInitialized = false;
    }
}