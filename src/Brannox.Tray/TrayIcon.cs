using System.Drawing;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Brannox.Tray;

public sealed class TrayIcon : NativeWindow, IDisposable
{
    private const int MouseMessage = 0x8001;
    private const int LeftButtonUp = 0x0202;
    private const int RightButtonUp = 0x0205;
    private const int MaxTextLength = 127;
    private static readonly int TaskbarCreatedMessage = RegisterWindowMessage("TaskbarCreated");
    private readonly Guid _identity = IdentityOf(Environment.ProcessPath ?? Application.ExecutablePath);
    private readonly ContextMenuStrip _menu;
    private Icon? _icon;
    private string _text = string.Empty;
    private bool _usesIdentity = true;
    private bool _added;

    public TrayIcon(ContextMenuStrip menu)
    {
        _menu = menu;
        CreateHandle(new CreateParams { Caption = "Brannox tray icon" });
    }

    public event Action? Clicked;

    public void Show(Icon icon, string text)
    {
        _icon = icon;
        _text = text.Length <= MaxTextLength ? text : text[..MaxTextLength];
        if (!_added || !Send(Operation.Modify)) Add();
    }

    public void Dispose()
    {
        if (Handle == IntPtr.Zero) return;
        Send(Operation.Delete);
        _added = false;
        DestroyHandle();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == MouseMessage)
        {
            HandleMouse((int)message.LParam);
            return;
        }
        if (message.Msg == TaskbarCreatedMessage && _icon is not null) Add();
        base.WndProc(ref message);
    }

    private void HandleMouse(int action)
    {
        if (action == LeftButtonUp) Clicked?.Invoke();
        if (action != RightButtonUp) return;
        SetForegroundWindow(Handle);
        _menu.Show(Cursor.Position);
    }

    private void Add()
    {
        _usesIdentity = true;
        Send(Operation.Delete);
        _added = Send(Operation.Add);
        if (_added) return;
        _usesIdentity = false;
        _added = Send(Operation.Add);
    }

    private bool Send(Operation operation)
    {
        var data = new NotifyIconData
        {
            Size = Marshal.SizeOf<NotifyIconData>(),
            Window = Handle,
            Id = 1,
            Flags = Contents.Message | Contents.Icon | Contents.Text | (_usesIdentity ? Contents.Identity : 0),
            CallbackMessage = MouseMessage,
            Icon = _icon?.Handle ?? IntPtr.Zero,
            Text = _text,
            Info = string.Empty,
            InfoTitle = string.Empty,
            Identity = _usesIdentity ? _identity : Guid.Empty,
        };
        return ShellNotifyIcon(operation, ref data);
    }

    private static Guid IdentityOf(string executable) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes(executable.ToUpperInvariant())).AsSpan(0, 16));

    private enum Operation
    {
        Add = 0,
        Modify = 1,
        Delete = 2,
    }

    [Flags]
    private enum Contents
    {
        Message = 0x01,
        Icon = 0x02,
        Text = 0x04,
        Identity = 0x20,
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public int Size;
        public IntPtr Window;
        public int Id;
        public Contents Flags;
        public int CallbackMessage;
        public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Text;
        public int State;
        public int StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public int Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public int InfoFlags;
        public Guid Identity;
        public IntPtr BalloonIcon;
    }

    [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShellNotifyIcon(Operation operation, ref NotifyIconData data);

    [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode)]
    private static extern int RegisterWindowMessage(string name);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr window);
}
