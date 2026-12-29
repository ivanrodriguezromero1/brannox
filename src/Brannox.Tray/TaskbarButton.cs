using System.Drawing;

namespace Brannox.Tray;

public sealed class TaskbarButton : Form
{
    private const int SystemCommandMessage = 0x0112;
    private const int RestoreCommand = 0xF120;
    private const int MaximizeCommand = 0xF030;
    private const int CommandMask = 0xFFF0;

    public TaskbarButton()
    {
        Text = "Brannox";
        ShowInTaskbar = true;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(200, 100);
        WindowState = FormWindowState.Minimized;
    }

    public event Action? Clicked;

    protected override bool ShowWithoutActivation => true;

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == SystemCommandMessage)
        {
            var command = (int)(message.WParam.ToInt64() & CommandMask);
            if (command is RestoreCommand or MaximizeCommand)
            {
                Clicked?.Invoke();
                return;
            }
        }
        base.WndProc(ref message);
    }
}
