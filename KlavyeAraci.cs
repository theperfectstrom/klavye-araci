// Klavye Araci: A4Tech medya modu (F1-F12 -> medya tuslari, Scroll Lock ile ac/kapat)
// ve Caps Lock / Num Lock / medya modu ekran bildirimi. Pause/Break: bilgisayari uyut. Tek exe, ek kurulum gerektirmez.
// Ayarlar: %APPDATA%\KlavyeAraci\ayarlar.ini
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        bool close = args.Length > 0 && (args[0] == "/kapat" || args[0] == "/close");
        bool created;
        using (var mutex = new Mutex(true, @"Local\KlavyeAraci.Tek", out created))
        using (var quit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\KlavyeAraci.Kapat"))
        {
            if (close || !created) { if (!created) quit.Set(); return; }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var app = new TrayApp(quit)) Application.Run();
        }
    }
}

sealed class Settings
{
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KlavyeAraci");
    static readonly string FilePath = Path.Combine(Dir, "ayarlar.ini");

    public static readonly Dictionary<string, byte> Targets = new Dictionary<string, byte>(StringComparer.OrdinalIgnoreCase)
    {
        {"Volume_Mute",0xAD},{"Volume_Down",0xAE},{"Volume_Up",0xAF},{"Media_Next",0xB0},{"Media_Prev",0xB1},
        {"Media_Stop",0xB2},{"Media_Play_Pause",0xB3},{"Launch_Mail",0xB4},{"Launch_Media",0xB5},{"Launch_App1",0xB6},
        {"Launch_App2",0xB7},{"Browser_Back",0xA6},{"Browser_Forward",0xA7},{"Browser_Refresh",0xA8},{"Browser_Stop",0xA9},
        {"Browser_Search",0xAA},{"Browser_Favorites",0xAB},{"Browser_Home",0xAC}
    };
    static readonly string[] Defaults = {"Launch_Media","Volume_Down","Volume_Up","Volume_Mute","Media_Prev","Media_Next","Media_Play_Pause","Media_Stop","","","",""};

    public bool MediaEnabled = true;
    public bool LockNotices = true;
    public readonly Dictionary<int, byte> Map = new Dictionary<int, byte>(); // F-key vk -> media vk

    public static Settings Load()
    {
        var s = new Settings();
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        bool exists = File.Exists(FilePath);
        if (exists)
        {
            string section = "";
            foreach (var raw in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == ';') continue;
                if (line[0] == '[') { section = line.Trim('[', ']'); continue; }
                int eq = line.IndexOf('=');
                if (eq > 0) values[section + "." + line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
        }
        string v;
        if (values.TryGetValue("General.Enabled", out v)) s.MediaEnabled = v == "1";
        if (values.TryGetValue("General.LockNotices", out v)) s.LockNotices = v == "1";
        for (int i = 1; i <= 12; i++)
        {
            string target = exists && values.ContainsKey("Mappings.F" + i) ? values["Mappings.F" + i] : Defaults[i - 1];
            byte vk;
            if (Targets.TryGetValue(target, out vk)) s.Map[0x6F + i] = vk;
        }
        if (!exists) s.Save();
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var sb = new StringBuilder();
            sb.AppendLine("; Klavye Araci ayarlari. Degisiklikten sonra programi yeniden baslatin.");
            sb.AppendLine("; Gecerli hedefler: " + string.Join(", ", Targets.Keys));
            sb.AppendLine("[General]");
            sb.AppendLine("Enabled=" + (MediaEnabled ? "1" : "0"));
            sb.AppendLine("LockNotices=" + (LockNotices ? "1" : "0"));
            sb.AppendLine("[Mappings]");
            for (int i = 1; i <= 12; i++)
            {
                byte vk; string name = "";
                if (Map.TryGetValue(0x6F + i, out vk))
                    foreach (var kv in Targets) if (kv.Value == vk) { name = kv.Key; break; }
                sb.AppendLine("F" + i + "=" + name);
            }
            File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
        }
        catch (Exception) { }
    }

    public static string FilePathForUser { get { return FilePath; } }
}

sealed class TrayApp : IDisposable
{
    const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
    const int VK_PAUSE = 0x13, VK_CAPITAL = 0x14, VK_NUMLOCK = 0x90, VK_SCROLL = 0x91;
    static readonly IntPtr Marker = (IntPtr)0x4B4C5641; // "KLVA": kendi gonderdigimiz tuslari tanir

    delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] struct INPUT { [FieldOffset(0)] public uint type; [FieldOffset(8)] public KEYBDINPUT ki; [FieldOffset(8)] MOUSEPAD pad; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEPAD { public int a, b; public uint c, d, e; public IntPtr f; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] static extern short GetKeyState(int vk);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);

    readonly Settings settings = Settings.Load();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Osd osd = new Osd();
    readonly ToolStripMenuItem mediaItem, lockItem, startupItem;
    readonly HookProc hookProc;
    readonly HashSet<int> swallowed = new HashSet<int>();
    readonly RegisteredWaitHandle quitWait;
    readonly Control ui = new Control();
    Icon iconOn, iconOff;
    IntPtr hook;

    public TrayApp(EventWaitHandle quit)
    {
        ui.CreateControl();
        iconOn = MakeIcon(true); iconOff = MakeIcon(false);
        var menu = new ContextMenuStrip();
        mediaItem = new ToolStripMenuItem("Medya modunu aç/kapat  (Scroll Lock)", null, (s, e) => ToggleMedia());
        mediaItem.Font = new Font(mediaItem.Font, FontStyle.Bold);
        lockItem = new ToolStripMenuItem("Caps / Num Lock bildirimi", null, (s, e) => { settings.LockNotices = !settings.LockNotices; settings.Save(); Refresh(); });
        startupItem = new ToolStripMenuItem("Windows açılışında başlat", null, (s, e) => { Startup.Set(!Startup.IsSet()); Refresh(); });
        menu.Items.Add(mediaItem);
        menu.Items.Add(new ToolStripMenuItem("Durumu göster", null, (s, e) => ShowStatus()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(lockItem);
        menu.Items.Add(startupItem);
        menu.Items.Add(new ToolStripMenuItem("Ayar dosyasını aç", null, (s, e) => { settings.Save(); Process.Start("notepad.exe", "\"" + Settings.FilePathForUser + "\""); }));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Çıkış", null, (s, e) => Application.Exit()));
        tray.ContextMenuStrip = menu;
        tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ToggleMedia(); };
        tray.Visible = true;
        Refresh();

        hookProc = HookCallback;
        hook = SetWindowsHookEx(WH_KEYBOARD_LL, hookProc, GetModuleHandle(null), 0);
        if (hook == IntPtr.Zero) MessageBox.Show("Klavye kancası kurulamadı.", "Klavye Aracı", MessageBoxButtons.OK, MessageBoxIcon.Error);
        quitWait = ThreadPool.RegisterWaitForSingleObject(quit, (o, t) => ui.BeginInvoke((Action)Application.Exit), null, -1, true);
    }

    IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0) return CallNextHookEx(hook, code, wParam, lParam);
        var k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
        if (k.extra == Marker) return CallNextHookEx(hook, code, wParam, lParam);
        int msg = (int)wParam, vk = (int)k.vkCode;
        bool down = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN, up = msg == WM_KEYUP || msg == WM_SYSKEYUP;

        if (vk == VK_SCROLL)
        {
            if (down && !swallowed.Contains(vk)) { swallowed.Add(vk); ui.BeginInvoke((Action)ToggleMedia); }
            if (up) swallowed.Remove(vk);
            return (IntPtr)1; // Scroll Lock isigini degistirmeden medya modunu cevirir
        }
        if (vk == VK_PAUSE && (swallowed.Contains(vk) || !ModifierDown()))
        {
            if (down) swallowed.Add(vk);
            // Tus birakilinca uyut: basili tusun birakilmasi PC'yi hemen geri uyandirmasin
            if (up && swallowed.Remove(vk)) ui.BeginInvoke((Action)Sleep);
            return (IntPtr)1;
        }
        if ((vk == VK_CAPITAL || vk == VK_NUMLOCK) && up && settings.LockNotices)
            ui.BeginInvoke((Action)(() => ShowLock(vk)));

        byte media;
        if (settings.Map.TryGetValue(vk, out media))
        {
            if (down && settings.MediaEnabled && !ModifierDown()) { swallowed.Add(vk); ui.BeginInvoke((Action)(() => Send(media))); return (IntPtr)1; }
            if (up && swallowed.Remove(vk)) return (IntPtr)1;
        }
        return CallNextHookEx(hook, code, wParam, lParam);
    }

    static bool ModifierDown()
    {
        foreach (int m in new[] { 0x11, 0x12, 0x10, 0x5B, 0x5C }) if ((GetAsyncKeyState(m) & 0x8000) != 0) return true;
        return false;
    }

    static void Send(byte vk)
    {
        var inputs = new INPUT[2];
        inputs[0].type = 1; inputs[0].ki.vk = vk; inputs[0].ki.flags = 1; inputs[0].ki.extra = Marker;
        inputs[1].type = 1; inputs[1].ki.vk = vk; inputs[1].ki.flags = 1 | 2; inputs[1].ki.extra = Marker;
        SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
    }

    static void Sleep()
    {
        if (!Application.SetSuspendState(PowerState.Suspend, false, false))
            MessageBox.Show("Bilgisayar uyku moduna alınamadı.", "Klavye Aracı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    void ToggleMedia()
    {
        settings.MediaEnabled = !settings.MediaEnabled;
        settings.Save();
        Refresh();
        ShowStatus();
    }

    void ShowStatus() { osd.Show("Medya modu " + (settings.MediaEnabled ? "AÇIK" : "KAPALI"), settings.MediaEnabled); }

    void ShowLock(int vk)
    {
        bool on = (GetKeyState(vk) & 1) != 0;
        osd.Show((vk == VK_CAPITAL ? "Caps Lock " : "Num Lock ") + (on ? "AÇIK" : "KAPALI"), on);
    }

    void Refresh()
    {
        mediaItem.Checked = settings.MediaEnabled;
        lockItem.Checked = settings.LockNotices;
        startupItem.Checked = Startup.IsSet();
        tray.Icon = settings.MediaEnabled ? iconOn : iconOff;
        tray.Text = "Klavye Aracı\nMedya modu " + (settings.MediaEnabled ? "AÇIK" : "KAPALI") + "\nScroll Lock: aç/kapat";
    }

    static Icon MakeIcon(bool on)
    {
        using (var bmp = new Bitmap(32, 32))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(on ? Color.FromArgb(46, 160, 67) : Color.FromArgb(110, 110, 110)))
                g.FillEllipse(b, 1, 1, 30, 30);
            using (var w = new SolidBrush(Color.White))
                g.FillPolygon(w, new[] { new Point(12, 8), new Point(12, 24), new Point(24, 16) });
            return Icon.FromHandle(bmp.GetHicon());
        }
    }

    public void Dispose()
    {
        if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
        quitWait.Unregister(null);
        tray.Visible = false;
        tray.Dispose();
        osd.Dispose();
    }
}

static class Startup
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "Klavye Araci";
    public static bool IsSet()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
        {
            var v = k == null ? null : k.GetValue(Name) as string;
            return v != null && v.Trim('"').Equals(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase);
        }
    }
    public static void Set(bool on)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (on) k.SetValue(Name, "\"" + Application.ExecutablePath + "\"");
            else k.DeleteValue(Name, false);
        }
    }
}

// Ekranin altinda, odak almayan ve tiklamalari gecirten kisa bildirim
sealed class Osd : Form
{
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1300 };
    string text = ""; bool on;

    public Osd()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(32, 32, 32);
        Font = new Font("Segoe UI", 14f);
        Opacity = 0.92;
        DoubleBuffered = true;
        timer.Tick += (s, e) => { timer.Stop(); Hide(); };
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x00000020 | 0x00000080 | 0x00000008; return cp; } // NOACTIVATE|TRANSPARENT|TOOLWINDOW|TOPMOST
    }

    public void Show(string message, bool state)
    {
        text = message; on = state;
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size = new Size(396, 52);
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Bottom - Height - 28);
        using (var path = Rounded(new Rectangle(0, 0, Width, Height), 12)) Region = new Region(path);
        if (!Visible) Show(); else Invalidate();
        timer.Stop(); timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        using (var dot = new SolidBrush(on ? Color.FromArgb(63, 185, 80) : Color.FromArgb(140, 140, 140)))
            g.FillEllipse(dot, 22, Height / 2 - 6, 12, 12);
        TextRenderer.DrawText(g, text, Font, new Rectangle(40, 0, Width - 58, Height), Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    static GraphicsPath Rounded(Rectangle r, int radius)
    {
        var p = new GraphicsPath(); int d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
}
