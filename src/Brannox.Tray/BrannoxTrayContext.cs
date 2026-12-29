using Brannox.Core.Ports;

namespace Brannox.Tray;

public sealed class BrannoxTrayContext : ApplicationContext, IStatusSink
{
    private readonly NotifyIcon _trayIcon;
    private readonly TaskbarButton _taskbarButton;
    private readonly ToolStripMenuItem _toggleItem;
    private readonly SynchronizationContext _ui;
    private readonly Func<IStatusSink, CancellationToken, Task> _runAssistant;
    private CancellationTokenSource? _session;
    private Task _running = Task.CompletedTask;
    private bool _exiting;

    public BrannoxTrayContext(Func<IStatusSink, CancellationToken, Task> runAssistant)
    {
        _runAssistant = runAssistant;
        _ui = new WindowsFormsSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(_ui);
        _toggleItem = new ToolStripMenuItem("Start listening", null, (_, _) => Toggle());
        var menu = new ContextMenuStrip();
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => RequestExit()));
        _trayIcon = new NotifyIcon { ContextMenuStrip = menu };
        _trayIcon.MouseClick += (_, click) =>
        {
            if (click.Button == MouseButtons.Left) Toggle();
        };
        _taskbarButton = new TaskbarButton();
        _taskbarButton.Clicked += Toggle;
        _taskbarButton.FormClosing += (_, closing) =>
        {
            if (_exiting) return;
            closing.Cancel = closing.CloseReason == CloseReason.UserClosing;
            RequestExit();
        };
        Show(AssistantStatus.Off);
        _trayIcon.Visible = true;
        _taskbarButton.Show();
    }

    public void Report(AssistantStatus status) => _ui.Post(_ => Show(status), null);

    public void RequestExit() => _ui.Post(async _ => await ExitAsync(), null);

    private void Show(AssistantStatus status)
    {
        if (_exiting) return;
        var icon = TrayIconPainter.For(status);
        _trayIcon.Icon = icon;
        _trayIcon.Text = $"Brannox ({status.ToString().ToLowerInvariant()})";
        _taskbarButton.Icon = icon;
        _toggleItem.Text = _session is null ? "Start listening" : "Stop listening";
    }

    private void Toggle()
    {
        if (_session is null) Start();
        else Stop();
    }

    private void Start()
    {
        var session = new CancellationTokenSource();
        var previous = _running;
        _session = session;
        _running = RunSessionAsync(session, previous);
    }

    private async Task RunSessionAsync(CancellationTokenSource session, Task previous)
    {
        await previous;
        await Task.Run(() => _runAssistant(new SessionStatusSink(this, session.Token), session.Token));
        if (_session != session) return;
        _session = null;
        _toggleItem.Text = "Start listening";
    }

    private void Stop()
    {
        _session?.Cancel();
        _session = null;
        Show(AssistantStatus.Off);
    }

    private async Task ExitAsync()
    {
        if (_exiting) return;
        Stop();
        _exiting = true;
        try
        {
            await _running.WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (TimeoutException)
        {
        }
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _taskbarButton.Close();
        ExitThread();
    }

    private sealed class SessionStatusSink(IStatusSink target, CancellationToken session) : IStatusSink
    {
        public void Report(AssistantStatus status)
        {
            if (!session.IsCancellationRequested) target.Report(status);
        }
    }
}
