using Brannox.Core.Ports;

namespace Brannox.Tray;

public sealed class BrannoxTrayContext : ApplicationContext, IStatusSink
{
    private const int MaxTooltipLength = 127;
    private string? _lastError;
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _toggleItem;
    private readonly SynchronizationContext _ui;
    private readonly Func<IStatusSink, CancellationToken, Task> _runAssistant;
    private CancellationTokenSource? _session;
    private Task _running = Task.CompletedTask;

    public BrannoxTrayContext(Func<IStatusSink, CancellationToken, Task> runAssistant)
    {
        _runAssistant = runAssistant;
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _toggleItem = new ToolStripMenuItem("Start listening", null, (_, _) => Toggle());
        var menu = new ContextMenuStrip();
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new ToolStripMenuItem("Exit", null, async (_, _) => await ExitAsync()));
        _icon = new NotifyIcon
        {
            Icon = TrayIconPainter.Paint(AssistantStatus.Off),
            Text = "Brannox (off)",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.MouseClick += (_, click) =>
        {
            if (click.Button == MouseButtons.Left) Toggle();
        };
    }

    public void Report(AssistantStatus status, string? detail = null)
    {
        _ui.Post(_ =>
        {
            if (status == AssistantStatus.Error) _lastError = detail ?? "Unknown error";
            if (status == AssistantStatus.Speaking) _lastError = null;
            _icon.Icon = TrayIconPainter.Paint(status);
            _icon.Text = BuildTooltip(status);
            _toggleItem.Text = _session is null ? "Start listening" : "Stop listening";
        }, null);
    }

    private string BuildTooltip(AssistantStatus status)
    {
        var text = $"Brannox ({status.ToString().ToLowerInvariant()})";
        if (_lastError is not null) text += $"\nLast error: {_lastError}";
        return text.Length > MaxTooltipLength ? text[..MaxTooltipLength] : text;
    }

    private void Toggle()
    {
        if (_session is null) Start();
        else Stop();
    }

    private void Start()
    {
        var session = new CancellationTokenSource();
        _session = session;
        _lastError = null;
        _running = RunSessionAsync(session);
    }

    private async Task RunSessionAsync(CancellationTokenSource session)
    {
        await Task.Run(() => _runAssistant(this, session.Token));
        _ui.Post(_ =>
        {
            if (_session != session) return;
            _session = null;
            _toggleItem.Text = "Start listening";
        }, null);
    }

    private void Stop()
    {
        _session?.Cancel();
        _session = null;
        Report(AssistantStatus.Off);
    }

    private async Task ExitAsync()
    {
        Stop();
        try
        {
            await _running.WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (Exception)
        {
        }
        _icon.Visible = false;
        _icon.Dispose();
        ExitThread();
    }
}
