using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using SnapIt.Application.Contracts;
using SnapIt.Common;

namespace SnapIt.Application;

public class ScreenManager : IScreenManager
{
    private const uint WM_DISPLAYCHANGE = 0x007E;
    private const uint WM_SETTINGCHANGE = 0x001A;
    private const uint WM_DPICHANGED = 0x02E0;
    private const uint SPI_SETWORKAREA = 0x002F;
    private const uint SPI_SETLOGICALDPIOVERRIDE = 0x009F;
    private static readonly TimeSpan DebounceInterval = TimeSpan.FromMilliseconds(500);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string lpString);

    private readonly uint taskbarCreatedMessage = RegisterWindowMessage("TaskbarCreated");

    private ISnapManager? snapManager;
    private HwndSource? hwndSource;
    private HwndSourceHook? wndProcHook;
    private DispatcherTimer? debounceTimer;

    public bool IsInitialized { get; private set; }

    public void SetSnapManager(ISnapManager snapManager)
    {
        this.snapManager = snapManager;
    }

    public async Task InitializeAsync()
    {
        if (IsInitialized)
        {
            return;
        }

        var mainWindow = System.Windows.Application.Current.MainWindow;
        hwndSource = HwndSource.FromHwnd(new WindowInteropHelper(mainWindow).Handle);
        wndProcHook = new HwndSourceHook(WndProc);
        hwndSource?.AddHook(wndProcHook);

        debounceTimer = new DispatcherTimer(DispatcherPriority.Normal, mainWindow.Dispatcher)
        {
            Interval = DebounceInterval
        };
        debounceTimer.Tick += DebounceTimer_Tick;

        SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
        SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;

        IsInitialized = true;
    }

    public void Dispose()
    {
        if (!IsInitialized)
        {
            return;
        }

        SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
        SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;

        if (debounceTimer != null)
        {
            debounceTimer.Stop();
            debounceTimer.Tick -= DebounceTimer_Tick;
            debounceTimer = null;
        }

        if (hwndSource != null && wndProcHook != null)
        {
            hwndSource.RemoveHook(wndProcHook);
            hwndSource = null;
            wndProcHook = null;
        }

        IsInitialized = false;
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        var uMsg = (uint)msg;

        if (uMsg == WM_DISPLAYCHANGE)
        {
            Dev.Log("WM_DISPLAYCHANGE");
            ScheduleScreenChanged();
        }
        else if (uMsg == WM_DPICHANGED)
        {
            Dev.Log("WM_DPICHANGED");
            ScheduleScreenChanged();
        }
        else if (uMsg == WM_SETTINGCHANGE)
        {
            var spiAction = (uint)wParam;
            if (spiAction == 0 || spiAction == SPI_SETWORKAREA || spiAction == SPI_SETLOGICALDPIOVERRIDE)
            {
                Dev.Log($"WM_SETTINGCHANGE (wParam=0x{spiAction:X})");
                ScheduleScreenChanged();
            }
        }
        else if (taskbarCreatedMessage != 0 && uMsg == taskbarCreatedMessage)
        {
            Dev.Log("TaskbarCreated");
            ScheduleScreenChanged();
        }

        return nint.Zero;
    }

    private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            Dev.Log("PowerModes.Resume");
            ScheduleScreenChanged();
        }
    }

    private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionUnlock)
        {
            Dev.Log("SessionSwitchReason.SessionUnlock");
            ScheduleScreenChanged();
        }
    }

    private void ScheduleScreenChanged()
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher == null)
        {
            return;
        }

        if (!dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(ScheduleScreenChanged);
            return;
        }

        if (debounceTimer != null)
        {
            debounceTimer.Stop();
            debounceTimer.Start();
        }
    }

    private void DebounceTimer_Tick(object? sender, EventArgs e)
    {
        debounceTimer?.Stop();
        snapManager?.ScreenChangedEvent();
    }
}