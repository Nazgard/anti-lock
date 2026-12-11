using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class AntiLock
{
    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public MOUSEINPUT mi; }

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint n, INPUT[] inputs, int size);

    [DllImport("kernel32.dll")]
    static extern uint SetThreadExecutionState(uint flags);

    const uint INPUT_MOUSE = 0, MOUSEEVENTF_MOVE = 0x0001;
    const uint ES_CONTINUOUS = 0x80000000, ES_SYSTEM_REQUIRED = 0x1, ES_DISPLAY_REQUIRED = 0x2;

    static bool enabled = true;

    static void Nudge()
    {
        // Сдвиг на 1 пиксель и обратно через SendInput — это сбрасывает таймер простоя Windows
        var inputs = new INPUT[2];
        inputs[0].type = INPUT_MOUSE; inputs[0].mi.dx = 1;  inputs[0].mi.dwFlags = MOUSEEVENTF_MOVE;
        inputs[1].type = INPUT_MOUSE; inputs[1].mi.dx = -1; inputs[1].mi.dwFlags = MOUSEEVENTF_MOVE;
        SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
    }

    [STAThread]
    static void Main()
    {
        bool createdNew;
        using (var mutex = new Mutex(true, "AntiLock_SingleInstance", out createdNew))
        {
            if (!createdNew) return;

            Application.EnableVisualStyles();
            SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);

            var toggleItem = new ToolStripMenuItem("Включено") { Checked = true };
            var menu = new ContextMenuStrip();
            menu.Items.Add(toggleItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Выход", null, (s, e) => Application.Exit());

            var tray = new NotifyIcon
            {
                Icon = SystemIcons.Shield,
                Text = "AntiLock: включено",
                ContextMenuStrip = menu,
                Visible = true
            };

            Action toggle = () =>
            {
                enabled = !enabled;
                toggleItem.Checked = enabled;
                tray.Text = enabled ? "AntiLock: включено" : "AntiLock: выключено";
                SetThreadExecutionState(enabled
                    ? ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED
                    : ES_CONTINUOUS);
            };
            toggleItem.Click += (s, e) => toggle();
            tray.DoubleClick += (s, e) => toggle();

            var timer = new System.Windows.Forms.Timer { Interval = 60 * 1000 };
            timer.Tick += (s, e) => { if (enabled) Nudge(); };
            timer.Start();

            Application.ApplicationExit += (s, e) =>
            {
                timer.Stop();
                tray.Visible = false;
                SetThreadExecutionState(ES_CONTINUOUS);
            };

            Application.Run();
        }
    }
}
