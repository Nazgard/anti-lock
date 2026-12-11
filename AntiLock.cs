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
    struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Explicit)]
    struct INPUTUNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public INPUTUNION u; }

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint n, INPUT[] inputs, int size);

    [DllImport("kernel32.dll")]
    static extern uint SetThreadExecutionState(uint flags);

    const uint INPUT_MOUSE = 0, INPUT_KEYBOARD = 1, MOUSEEVENTF_MOVE = 0x0001;
    const uint KEYEVENTF_KEYUP = 0x0002;
    const ushort VK_F15 = 0x7E, SCAN_F15 = 0x66;
    const uint ES_CONTINUOUS = 0x80000000, ES_SYSTEM_REQUIRED = 0x1, ES_DISPLAY_REQUIRED = 0x2;

    static bool enabled = true;

    static void Send(params INPUT[] inputs)
    {
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
    }

    static INPUT Move(int dx)
    {
        var i = new INPUT { type = INPUT_MOUSE };
        i.u.mi.dx = dx; i.u.mi.dwFlags = MOUSEEVENTF_MOVE;
        return i;
    }

    static INPUT Key(bool up)
    {
        var i = new INPUT { type = INPUT_KEYBOARD };
        i.u.ki.wVk = VK_F15; i.u.ki.wScan = SCAN_F15; i.u.ki.dwFlags = up ? KEYEVENTF_KEYUP : 0;
        return i;
    }

    static void Nudge()
    {
        // Сдвиг мыши на 1 пиксель и обратно. Между сдвигами пауза: иначе оба события
        // склеиваются, курсор "не двигался", и RDP-клиент ничего не передаёт на удалённый стол.
        Send(Move(1));
        Thread.Sleep(100);
        Send(Move(-1));

        // Нажатие F15: эту клавишу почти ничто не использует, но RDP-клиент (mstsc)
        // передаёт её на удалённый рабочий стол, и там тоже сбрасывается таймер простоя.
        // Скан-код нужен, потому что RDP пересылает именно скан-коды.
        Send(Key(false), Key(true));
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

            var timer = new System.Windows.Forms.Timer { Interval = 30 * 1000 };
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
