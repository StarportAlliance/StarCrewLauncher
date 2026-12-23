using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;

namespace StarportAlliance.StarCrewLauncher.Platform;

internal sealed class TaskbarProgressService : IDisposable
{
    private const ulong Scale = 10000;

    private readonly nint _windowHandle;
    private readonly ILogger<TaskbarProgressService> _logger;
    private ITaskbarList3? _taskbar;
    private TBPFLAG _state = TBPFLAG.TBPF_NOPROGRESS;

    public TaskbarProgressService(nint windowHandle, ILogger<TaskbarProgressService> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _windowHandle = windowHandle;
        _logger = logger;
    }

    public void SetIndeterminate()
    {
        if (_state == TBPFLAG.TBPF_INDETERMINATE)
        {
            return;
        }

        TryUpdate(
            TBPFLAG.TBPF_INDETERMINATE,
            taskbar => taskbar.SetProgressState(new HWND(_windowHandle), TBPFLAG.TBPF_INDETERMINATE)
        );
    }

    public void SetDeterminate(double percent)
    {
        ulong completed = (ulong)
            Math.Round(Math.Clamp(percent, 0, 100) * (Scale / 100), MidpointRounding.AwayFromZero);
        bool stateChanged = _state != TBPFLAG.TBPF_NORMAL;
        TryUpdate(
            TBPFLAG.TBPF_NORMAL,
            taskbar =>
            {
                HWND hwnd = new(_windowHandle);
                taskbar.SetProgressValue(hwnd, completed, Scale);
                if (stateChanged)
                {
                    taskbar.SetProgressState(hwnd, TBPFLAG.TBPF_NORMAL);
                }
            }
        );
    }

    public void Clear()
    {
        TryUpdate(
            TBPFLAG.TBPF_NOPROGRESS,
            taskbar => taskbar.SetProgressState(new HWND(_windowHandle), TBPFLAG.TBPF_NOPROGRESS)
        );
    }

    public void Dispose()
    {
        ReleaseTaskbar();
        GC.SuppressFinalize(this);
    }

    private void TryUpdate(TBPFLAG requestedState, Action<ITaskbarList3> update)
    {
        try
        {
            ITaskbarList3 taskbar = _taskbar ?? CreateTaskbar();
            update(taskbar);
            _state = requestedState;
        }
        catch (COMException ex)
        {
            _state = TBPFLAG.TBPF_NOPROGRESS;
            ReleaseTaskbar();
            _logger.LogDebug(ex, "任务栏进度更新失败，已重置连接");
        }
    }

    private static ITaskbarList3 CreateTaskbar()
    {
        ITaskbarList3 taskbar = (ITaskbarList3)new TaskbarList();
        try
        {
            taskbar.HrInit();
            return taskbar;
        }
        catch
        {
            if (Marshal.IsComObject(taskbar))
            {
                Marshal.FinalReleaseComObject(taskbar);
            }
            throw;
        }
    }

    private void ReleaseTaskbar()
    {
        if (_taskbar is not { } taskbar)
        {
            return;
        }

        _taskbar = null;
        if (Marshal.IsComObject(taskbar))
        {
            Marshal.FinalReleaseComObject(taskbar);
        }
    }
}
