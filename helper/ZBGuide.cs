// ZBGuide.exe - tooltip server and hotkey settings for the ZBrush "学习指南" plugin.
// Build: build_helper.bat (csc from .NET Framework 4, C# 5 syntax only).
//
//   ZBGuide.exe start      start the tooltip server if it is not running, return at once
//   ZBGuide.exe stop       ask the server to quit
//   ZBGuide.exe serve      (internal) the server: shows a tooltip for every new C:\ZBGuide\q.txt
//   ZBGuide.exe settings   hotkey dialog; writes C:\ZBGuide\hotkey.txt (key code) on OK
//   ZBGuide.exe show PATH  show the tooltip of an interface path (for testing)
//   ZBGuide.exe check      verify the knowledge base (prints a report to kbcheck.txt)
//
// q.txt is written by the ZScript: line 1 a sequence number, line 2 the interface path
// (for example "Tool:SubTool:Duplicate").
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    public static readonly string Base = AppDomain.CurrentDomain.BaseDirectory;
    const string MutexName = "ZBGuideTooltipServer_v1";

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "start";
        try { SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            if (mode == "start")
            {
                SafeDelete(Path.Combine(Base, "stop.flag"));
                if (!ServerRunning())
                {
                    ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, "serve");
                    psi.UseShellExecute = true;
                    psi.WorkingDirectory = Base;
                    Process.Start(psi);
                }
                return 0;
            }
            if (mode == "stop")
            {
                File.WriteAllText(Path.Combine(Base, "stop.flag"), "1");
                return 0;
            }
            if (mode == "serve")
            {
                bool created;
                using (Mutex m = new Mutex(true, MutexName, out created))
                {
                    if (!created) return 0;
                    Application.Run(new TipForm(null));
                }
                return 0;
            }
            if (mode == "settings")
            {
                Application.Run(new KeyForm());
                return 0;
            }
            if (mode == "manual")
            {
                string m = Path.Combine(Base, "manual.html");
                if (File.Exists(m)) Process.Start(m);
                return 0;
            }
            if (mode == "render" && args.Length > 2)
            {
                TipForm.Render(args[1], args[2]);
                return 0;
            }
            if (mode == "show" && args.Length > 1)
            {
                Application.Run(new TipForm(args[1]));
                return 0;
            }
            if (mode == "keycheck")
            {
                // keycheck CODE...: conflict report for key codes (testing the settings dialog logic)
                Dictionary<int, List<string>> used = Hotkeys.LoadUsed();
                StringBuilder b = new StringBuilder();
                for (int i = 1; i < args.Length; i++)
                {
                    int c; if (!int.TryParse(args[i], out c)) continue;
                    string why = Hotkeys.Reserved(c);
                    List<string> hits;
                    if (why == null && used.TryGetValue(c, out hits)) why = "冲突: " + string.Join(" | ", hits.ToArray());
                    b.AppendLine(c + " " + Hotkeys.Name(c) + " -> " + (why ?? "可用"));
                }
                File.WriteAllText(Path.Combine(Base, "keycheck.txt"), b.ToString(), new UTF8Encoding(false));
                return 0;
            }
            if (mode == "check")
            {
                KnowledgeBase kb = new KnowledgeBase();
                kb.Load(Path.Combine(Base, "kb"));
                File.WriteAllText(Path.Combine(Base, "kbcheck.txt"), kb.Report(), new UTF8Encoding(false));
                return kb.Errors.Count == 0 ? 0 : 1;
            }
        }
        catch (Exception e)
        {
            Log(mode + ": " + e);
            return 2;
        }
        return 0;
    }

    static bool ServerRunning()
    {
        Mutex m;
        if (Mutex.TryOpenExisting(MutexName, out m)) { m.Dispose(); return true; }
        return false;
    }

    public static void SafeDelete(string p)
    {
        try { if (File.Exists(p)) File.Delete(p); } catch { }
    }

    // "ZBrush", or a renamed copy such as "ZBrush 2024"
    public static bool IsZBrush(string processName)
    {
        return processName != null && processName.StartsWith("ZBrush", StringComparison.OrdinalIgnoreCase);
    }

    public static bool ZBrushRunning()
    {
        foreach (Process p in Process.GetProcesses())
        {
            bool z = IsZBrush(p.ProcessName);
            p.Dispose();
            if (z) return true;
        }
        return false;
    }

    public static void Log(string s)
    {
        try { File.AppendAllText(Path.Combine(Base, "log.txt"), DateTime.Now.ToString("s") + " " + s + "\r\n"); } catch { }
    }
}

// ---------------------------------------------------------------- knowledge base

class Entry
{
    public string Title = "";
    public string Shortcut = "";
    public List<string> Blocks = new List<string>();   // "p:text", "b:bullet", "w:warning"
    public string Keys = "";
    public string File = "";
}

class KnowledgeBase
{
    public Dictionary<string, Entry> Map = new Dictionary<string, Entry>();
    public Dictionary<string, string> Names = new Dictionary<string, string>(); // norm key -> Chinese title (for conflicts)
    public List<string> Errors = new List<string>();
    public int EntryCount;
    DateTime stamp = DateTime.MinValue;

    public static string Norm(string s)
    {
        StringBuilder b = new StringBuilder();
        foreach (char c in s.ToLowerInvariant())
            if (!char.IsWhiteSpace(c)) b.Append(c);
        return b.ToString();
    }

    public void LoadIfChanged(string dir)
    {
        DateTime newest = DateTime.MinValue;
        if (Directory.Exists(dir))
            foreach (string f in Directory.GetFiles(dir, "*.txt"))
            {
                DateTime t = System.IO.File.GetLastWriteTimeUtc(f);
                if (t > newest) newest = t;
            }
        if (newest != stamp) { Load(dir); stamp = newest; }
    }

    public void Load(string dir)
    {
        Map.Clear(); Errors.Clear(); EntryCount = 0;
        if (!Directory.Exists(dir)) { Errors.Add("缺少目录 " + dir); return; }
        string[] files = Directory.GetFiles(dir, "*.txt");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        foreach (string f in files) LoadFile(f);
    }

    void LoadFile(string f)
    {
        string[] lines = System.IO.File.ReadAllLines(f, Encoding.UTF8);
        Entry cur = null;
        StringBuilder para = null;
        string fname = Path.GetFileName(f);
        for (int i = 0; i < lines.Length; i++)
        {
            string raw = lines[i].TrimEnd();
            string t = raw.Trim();
            if (t.StartsWith("=="))
            {
                Flush(cur, ref para);
                cur = new Entry();
                cur.File = fname;
                cur.Keys = t.Substring(2).Trim();
                EntryCount++;
                foreach (string k in cur.Keys.Split(';'))
                {
                    string n = Norm(k);
                    if (n.Length == 0) continue;
                    if (Map.ContainsKey(n) && Map[n] != cur)
                        Errors.Add(fname + ":" + (i + 1) + " 重复的键 " + k.Trim() + "（之前在 " + Map[n].File + "）");
                    Map[n] = cur;
                }
                continue;
            }
            if (cur == null) continue;            // file header / comments
            if (t.StartsWith("//")) continue;
            if (t.Length == 0) { Flush(cur, ref para); continue; }
            if (t.StartsWith("# ")) { Flush(cur, ref para); cur.Title = t.Substring(2).Trim(); continue; }
            if (t.StartsWith("> ")) { Flush(cur, ref para); cur.Shortcut = t.Substring(2).Trim(); continue; }
            if (t.StartsWith("- ")) { Flush(cur, ref para); cur.Blocks.Add("b:" + t.Substring(2).Trim()); continue; }
            if (t.StartsWith("! ")) { Flush(cur, ref para); cur.Blocks.Add("w:" + t.Substring(2).Trim()); continue; }
            if (para == null) para = new StringBuilder();
            para.Append(t);
        }
        Flush(cur, ref para);
    }

    static void Flush(Entry e, ref StringBuilder para)
    {
        if (e != null && para != null && para.Length > 0) e.Blocks.Add("p:" + para.ToString());
        para = null;
    }

    // exact path, then path without the middle sub-palette, then wildcards
    public Entry Find(string path, out bool exact)
    {
        exact = true;
        string n = Norm(path);
        Entry e;
        if (Map.TryGetValue(n, out e)) return e;
        string[] parts = n.Split(':');
        if (parts.Length >= 3)
        {
            if (Map.TryGetValue(parts[0] + ":" + parts[parts.Length - 1], out e)) return e;
        }
        // "s.dynamic" style prefixed group members also try without the prefix
        string last = parts[parts.Length - 1];
        int dot = last.IndexOf('.');
        if (dot > 0 && dot <= 2 && parts.Length >= 2)
        {
            string head = string.Join(":", parts, 0, parts.Length - 1);
            if (Map.TryGetValue(head + ":" + last.Substring(dot + 1), out e)) return e;
        }
        exact = false;
        for (int k = parts.Length - 1; k >= 1; k--)
        {
            string w = string.Join(":", parts, 0, k) + ":*";
            if (Map.TryGetValue(w, out e)) return e;
        }
        return null;
    }

    public string Report()
    {
        StringBuilder b = new StringBuilder();
        b.AppendLine("条目数: " + EntryCount + "  键数: " + Map.Count);
        foreach (string s in Errors) b.AppendLine("错误: " + s);
        return b.ToString();
    }
}

// ---------------------------------------------------------------- tooltip window

class TipForm : Form
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int cmd);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int w, int h, uint flags);
    static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    const int SW_HIDE = 0, SW_SHOWNOACTIVATE = 4;
    const uint SWP_NOACTIVATE = 0x0010, SWP_SHOWWINDOW = 0x0040;

    // Show / hide with Win32 calls: a borderless window hidden through WinForms can come back minimized.
    void ShowTip(Rectangle r)
    {
        if (IsIconic(Handle)) ShowWindow(Handle, 9 /*SW_RESTORE*/);
        ShowWindow(Handle, SW_SHOWNOACTIVATE);
        SetWindowPos(Handle, HWND_TOPMOST, r.X, r.Y, r.Width, r.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
        tipShown = true;
    }

    void HideTip()
    {
        ShowWindow(Handle, SW_HIDE);
        tipShown = false;
    }

    bool tipShown;

    protected override void WndProc(ref Message m)
    {
        // never let the tooltip be minimized (WM_SYSCOMMAND / SC_MINIMIZE)
        if (m.Msg == 0x0112 && ((int)m.WParam & 0xFFF0) == 0xF020) return;
        base.WndProc(ref m);
    }

    static readonly Color Bg = Color.FromArgb(38, 38, 38);
    static readonly Color Frame = Color.FromArgb(90, 90, 90);
    static readonly Color TitleCol = Color.FromArgb(255, 160, 0);
    static readonly Color PathCol = Color.FromArgb(140, 140, 140);
    static readonly Color TextCol = Color.FromArgb(220, 220, 220);
    static readonly Color WarnCol = Color.FromArgb(255, 140, 110);
    static readonly Color KeyCol = Color.FromArgb(120, 200, 255);

    readonly KnowledgeBase kb = new KnowledgeBase();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly string qFile = Path.Combine(Program.Base, "q.txt");
    readonly string testPath;
    DateTime qStamp = DateTime.MinValue;
    long qLen = -1;
    Point anchor;
    DateTime shownAt;
    int tick;
    int noZBrush;
    bool mouseWasDown;

    Font fTitle, fPath, fText;
    float scale = 1f;
    List<Line> lines = new List<Line>();

    class Line { public string Text; public Font Font; public Color Color; public int Indent; public string Bullet; public int Gap; public Rectangle Box; }

    public TipForm(string testPath)
    {
        this.testPath = testPath;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Bg;
        DoubleBuffered = true;
        Text = "ZBGuide";
        using (Graphics g = CreateGraphics()) scale = g.DpiX / 96f;
        fTitle = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
        fPath = new Font("Microsoft YaHei UI", 8f);
        fText = new Font("Microsoft YaHei UI", 9.5f);
        timer.Interval = 50;
        timer.Tick += OnTick;
        Program.SafeDelete(Path.Combine(Program.Base, "stop.flag"));
        if (File.Exists(qFile))
        {
            FileInfo fi = new FileInfo(qFile);
            // a query written just before the server started is still shown
            if ((DateTime.Now - fi.LastWriteTime).TotalSeconds > 3) { qStamp = fi.LastWriteTimeUtc; qLen = fi.Length; }
        }
        if (testPath == "render") return;   // offscreen rendering only
        WriteAlive(true);
        if (testPath == null) KeyHook.Install(this);
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 /*NOACTIVATE*/ | 0x00000080 /*TOOLWINDOW*/ | 0x00000008 /*TOPMOST*/;
            return cp;
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Opacity = 0;
        Size = new Size(1, 1);
        timer.Start();
        BeginInvoke(new MethodInvoker(delegate { if (!tipShown) HideTip(); }));
        if (testPath != null) ShowFor(testPath);
    }

    void WriteAlive(bool on)
    {
        string p = Path.Combine(Program.Base, "alive.flag");
        try { if (on) File.WriteAllText(p, Process.GetCurrentProcess().Id.ToString()); else Program.SafeDelete(p); } catch { }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        WriteAlive(false);
        base.OnFormClosed(e);
    }

    void OnTick(object sender, EventArgs e)
    {
        tick++;
        try
        {
            if (tick % 20 == 0)
            {
                if (File.Exists(Path.Combine(Program.Base, "stop.flag")))
                {
                    Program.SafeDelete(Path.Combine(Program.Base, "stop.flag"));
                    Close(); return;
                }
                if (testPath == null)
                {
                    if (!File.Exists(Path.Combine(Program.Base, "alive.flag"))) WriteAlive(true);
                    if (!Program.ZBrushRunning()) noZBrush++; else noZBrush = 0;
                    if (noZBrush >= 3) { Close(); return; }
                }
            }
            if (File.Exists(qFile))
            {
                FileInfo fi = new FileInfo(qFile);
                if (fi.LastWriteTimeUtc != qStamp || fi.Length != qLen)
                {
                    qStamp = fi.LastWriteTimeUtc; qLen = fi.Length;
                    string path = ReadQuery();
                    if (path != null) { ShowFor(path); return; }
                }
            }
            if (snapPending && (DateTime.Now - shownAt).TotalMilliseconds > 300) Snap();
            if (tipShown) CheckHide();
        }
        catch (Exception ex) { Program.Log("tick: " + ex.Message); }
    }

    string ReadQuery()
    {
        for (int i = 0; i < 5; i++)
        {
            try
            {
                // interface titles with Chinese characters come back in the ANSI code page (GBK)
                byte[] raw = File.ReadAllBytes(qFile);
                string text;
                try { text = new UTF8Encoding(false, true).GetString(raw); }
                catch (ArgumentException) { text = Encoding.Default.GetString(raw); }
                string[] l = text.Replace("\r", "").Split('\n');
                if (l.Length >= 2 && l[1].Trim().Length > 0) return l[1].Trim();
                return null;
            }
            catch (IOException) { Thread.Sleep(20); }
        }
        return null;
    }

    void CheckHide()
    {
        Point p = Cursor.Position;
        double d = Math.Sqrt((p.X - anchor.X) * (p.X - anchor.X) + (p.Y - anchor.Y) * (p.Y - anchor.Y));
        bool down = (GetAsyncKeyState(0x01) & 0x8000) != 0 || (GetAsyncKeyState(0x02) & 0x8000) != 0 || (GetAsyncKeyState(0x04) & 0x8000) != 0;
        bool esc = (GetAsyncKeyState(0x1B) & 0x8000) != 0;
        bool timeout = (DateTime.Now - shownAt).TotalSeconds > 120;
        bool away = d > 45 * scale && !Bounds.Contains(p);
        bool clickNow = down && !mouseWasDown;
        mouseWasDown = down;
        bool lostFocus = false;
        if (testPath == null && (DateTime.Now - shownAt).TotalMilliseconds > 400)
        {
            uint pid;
            GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            try { lostFocus = !Program.IsZBrush(Process.GetProcessById((int)pid).ProcessName); }
            catch { lostFocus = false; }
        }
        if (away || clickNow || esc || timeout || lostFocus)
        {
            HideTip();
            if (testPath != null) Close();
        }
    }

    void ShowFor(string path)
    {
        kb.LoadIfChanged(Path.Combine(Program.Base, "kb"));
        BuildLines(path);
        anchor = Cursor.Position;
        Rectangle r = Place();
        shownAt = DateTime.Now;
        mouseWasDown = true;   // ignore a button that is still held
        Opacity = 0.97;
        ShowTip(r);
        Invalidate();
        if (File.Exists(Path.Combine(Program.Base, "debug_snap.flag")))
            Program.Log("show " + path + " state=" + WindowState + " vis=" + Visible + " bounds=" + Bounds + " iconic=" + IsIconic(Handle));
        snapPending = File.Exists(Path.Combine(Program.Base, "debug_snap.flag"));
    }

    void BuildLines(string path)
    {
        bool exact;
        Entry e = kb.Find(path, out exact);
        lines.Clear();
        string trimmed = path.TrimEnd(':', ' ');
        string shortName = trimmed;
        int c = trimmed.LastIndexOf(':');
        if (c >= 0) shortName = trimmed.Substring(c + 1).Trim();
        if (path.IndexOf(':') < 0 || path == "Document:Canvas")
        {
            // not an interface item path (blank area, divider, canvas border...)
            Entry root;
            if (kb.Map.TryGetValue("*", out root)) { e = root; exact = true; }
            path = "ZBrush";
        }

        if (e != null && exact)
        {
            Add(e.Title.Length > 0 ? e.Title : shortName, fTitle, TitleCol, 0, null, 0);
            Add(PrettyPath(path), fPath, PathCol, 0, null, 2);
            AddBlocks(e);
            if (e.Shortcut.Length > 0) Add("快捷键：" + e.Shortcut, fText, KeyCol, 0, null, 6);
        }
        else
        {
            Add(shortName, fTitle, TitleCol, 0, null, 0);
            Add(PrettyPath(path), fPath, PathCol, 0, null, 2);
            if (e != null)
            {
                Add("这个按钮还没有单独的说明，下面是它所在面板的介绍：", fText, PathCol, 0, null, 6);
                Add(e.Title, fText, TitleCol, 0, null, 4);
                AddBlocks(e);
            }
            else
            {
                Add("知识库里还没有这个功能的说明。", fText, TextCol, 0, null, 6);
                Add("可按住 Ctrl 悬停查看 ZBrush 自带的提示；也可以在 C:\\ZBGuide\\kb 里自己补充（见使用说明）。", fText, PathCol, 0, null, 4);
            }
        }
        Layout();
    }

    bool snapPending;

    // debug: grab what is really on screen (debug_snap.flag in the program folder)
    void Snap()
    {
        snapPending = false;
        Program.Log("snap state=" + WindowState + " vis=" + Visible + " bounds=" + Bounds + " iconic=" + IsIconic(Handle) + " opacity=" + Opacity);
        try
        {
            Rectangle r = Bounds;
            r.Inflate(30, 30);
            using (Bitmap bm = new Bitmap(r.Width, r.Height))
            {
                using (Graphics g = Graphics.FromImage(bm)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                bm.Save(Path.Combine(Program.Base, "tip_snap.png"), System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        catch (Exception ex) { Program.Log("snap: " + ex.Message); }
    }

    static string PrettyPath(string path)
    {
        return path.Replace(":", " › ");
    }

    void AddBlocks(Entry e)
    {
        bool first = true;
        foreach (string b in e.Blocks)
        {
            string kind = b.Substring(0, 2);
            string t = b.Substring(2);
            if (kind == "p:") Add(t, fText, TextCol, 0, null, first ? 8 : 6);
            else if (kind == "b:") Add(t, fText, TextCol, (int)(14 * scale), "•", first ? 8 : 3);
            else if (kind == "w:") Add(t, fText, WarnCol, (int)(14 * scale), "!", first ? 8 : 4);
            first = false;
        }
    }

    void Add(string text, Font f, Color col, int indent, string bullet, int gap)
    {
        Line l = new Line();
        l.Text = text; l.Font = f; l.Color = col; l.Indent = indent; l.Bullet = bullet; l.Gap = (int)(gap * scale);
        lines.Add(l);
    }

    const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    new void Layout()
    {
        int pad = (int)(10 * scale);
        int maxW = (int)(440 * scale);
        int w = 0;
        foreach (Line l in lines)
        {
            Size s = TextRenderer.MeasureText(l.Text, l.Font, new Size(maxW - l.Indent, int.MaxValue), Flags);
            w = Math.Max(w, s.Width + l.Indent);
        }
        w = Math.Min(Math.Max(w, (int)(200 * scale)), maxW);
        int y = pad;
        foreach (Line l in lines)
        {
            y += l.Gap;
            Size s = TextRenderer.MeasureText(l.Text, l.Font, new Size(w - l.Indent, int.MaxValue), Flags);
            l.Box = new Rectangle(pad + l.Indent, y, w - l.Indent, s.Height);
            y += s.Height;
        }
        tipSize = new Size(w + pad * 2, y + pad);
        Size = tipSize;
    }

    Size tipSize;

    Rectangle Place()
    {
        Rectangle wa = Screen.FromPoint(anchor).WorkingArea;
        int off = (int)(18 * scale);
        int x = anchor.X + off, y = anchor.Y + off;
        if (x + tipSize.Width > wa.Right) x = anchor.X - tipSize.Width - off / 2;
        if (y + tipSize.Height > wa.Bottom) y = anchor.Y - tipSize.Height - off / 2;
        if (x < wa.Left) x = wa.Left;
        if (y < wa.Top) y = wa.Top;
        Location = new Point(x, y);
        return new Rectangle(x, y, tipSize.Width, tipSize.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        DrawTip(e.Graphics, ClientSize.Width, ClientSize.Height);
    }

    // render the tooltip of an interface path to a PNG (for documentation)
    public static void Render(string path, string file)
    {
        using (TipForm f = new TipForm("render"))
        {
            f.kb.Load(Path.Combine(Program.Base, "kb"));
            f.BuildLines(path);
            using (Bitmap bm = new Bitmap(f.tipSize.Width, f.tipSize.Height))
            {
                using (Graphics g = Graphics.FromImage(bm))
                {
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    f.DrawTip(g, bm.Width, bm.Height);
                }
                bm.Save(file, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }

    void DrawTip(Graphics g, int W, int H)
    {
        g.Clear(Bg);
        using (Pen p = new Pen(Frame)) g.DrawRectangle(p, 0, 0, W - 1, H - 1);
        using (Pen p = new Pen(TitleCol, 2)) g.DrawLine(p, 1, 1, W - 2, 1);
        foreach (Line l in lines)
        {
            if (l.Bullet != null)
            {
                Rectangle bb = new Rectangle(l.Box.X - (int)(12 * scale), l.Box.Y, (int)(12 * scale), l.Box.Height);
                TextRenderer.DrawText(g, l.Bullet, l.Font, bb, l.Bullet == "!" ? WarnCol : TitleCol, TextFormatFlags.NoPrefix);
            }
            TextRenderer.DrawText(g, l.Text, l.Font, l.Box, l.Color, Flags);
        }
    }
}

// ---------------------------------------------------------------- hotkey dialog

class KeyForm : Form
{
    readonly TextBox box = new TextBox();
    readonly Label status = new Label();
    readonly Button ok = new Button();
    int code;
    string codeName = "";
    readonly Dictionary<int, List<string>> used = Hotkeys.LoadUsed();
    readonly KnowledgeBase kb = new KnowledgeBase();

    public KeyForm()
    {
        kb.Load(Path.Combine(Program.Base, "kb"));
        Text = "学习指南 - 设置快捷键";
        Font = new Font("Microsoft YaHei UI", 9.5f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(470, 230);

        Label tip = new Label();
        tip.Text = "点一下下面的框，然后按下想用的组合键（字母、数字或符号键，加上 Ctrl / Shift / Alt）。不能带 Ctrl。默认 Shift+Q。\n" +
                   "会自动检查是否和 ZBrush 自带快捷键、你自己存过的快捷键冲突。";
        tip.SetBounds(14, 12, 442, 44);
        Controls.Add(tip);

        box.ReadOnly = true;
        box.BackColor = Color.White;
        box.Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold);
        box.TextAlign = HorizontalAlignment.Center;
        box.SetBounds(14, 62, 442, 36);
        box.ShortcutsEnabled = false;
        box.KeyDown += OnKey;
        box.PreviewKeyDown += delegate(object s, PreviewKeyDownEventArgs a) { a.IsInputKey = true; };
        Controls.Add(box);

        status.SetBounds(14, 106, 442, 66);
        Controls.Add(status);

        ok.Text = "确定";
        ok.SetBounds(196, 182, 80, 30);
        ok.Enabled = false;
        ok.Click += delegate { Save(); };
        Controls.Add(ok);

        Button def = new Button();
        def.Text = "恢复默认";
        def.SetBounds(284, 182, 92, 30);
        def.Click += delegate { Try('q', false, true, false); };
        Controls.Add(def);

        Button cancel = new Button();
        cancel.Text = "取消";
        cancel.SetBounds(384, 182, 72, 30);
        cancel.Click += delegate { Close(); };
        Controls.Add(cancel);
        CancelButton = cancel;

        int cur = Hotkeys.ReadCurrent();
        if (cur > 0) { box.Text = Hotkeys.Name(cur); status.Text = "当前快捷键：" + Hotkeys.Name(cur); }
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;
        Keys k = e.KeyCode;
        if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu || k == Keys.LWin || k == Keys.RWin)
        {
            box.Text = Hotkeys.ModName(e.Control, e.Shift, e.Alt) + "…";
            return;
        }
        int baseCode = Hotkeys.BaseCode(k);
        if (baseCode == 0)
        {
            code = 0; ok.Enabled = false;
            box.Text = k.ToString();
            status.ForeColor = Color.Firebrick;
            status.Text = "这个键不能用。请用字母、数字或 ` - = [ ] ; ' , . / 这些键。";
            return;
        }
        Try(baseCode, e.Control, e.Shift, e.Alt);
    }

    void Try(int baseCode, bool ctrl, bool shift, bool alt)
    {
        int c = baseCode + (shift ? 256 : 0) + (ctrl ? 512 : 0) + (alt ? 1024 : 0);
        box.Text = Hotkeys.Name(c);
        List<string> hits;
        string problem = Hotkeys.Reserved(c);
        if (problem != null)
        {
            code = 0; ok.Enabled = false;
            status.ForeColor = Color.Firebrick;
            status.Text = problem;
            return;
        }
        if (used.TryGetValue(c, out hits))
        {
            code = 0; ok.Enabled = false;
            status.ForeColor = Color.Firebrick;
            StringBuilder b = new StringBuilder("✘ 冲突：这个组合键已经被用在\n");
            int n = 0;
            foreach (string p in hits)
            {
                if (n++ == 3) { b.Append("  ……\n"); break; }
                bool ex; Entry en = kb.Find(p, out ex);
                b.Append("  " + p + (en != null && ex && en.Title.Length > 0 ? "（" + en.Title + "）" : "") + "\n");
            }
            b.Append("请换一个。");
            status.Text = b.ToString();
            return;
        }
        code = c; codeName = Hotkeys.Name(c); ok.Enabled = true;
        status.ForeColor = Color.ForestGreen;
        status.Text = "✔ 没有发现冲突，可以使用 " + codeName + "。";
    }

    void Save()
    {
        if (code <= 0) return;
        File.WriteAllText(Path.Combine(Program.Base, "hotkey.txt"), code.ToString() + "\n", new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(Program.Base, "hotkey_name.txt"), codeName, new UTF8Encoding(false));
        Close();
    }
}

static class Hotkeys
{
    // ZBrush key code: lower-case character code, Shift +256, Ctrl +512, Alt +1024.
    // F1..F10 = 80..89 (seen in StartupHotkeys.txt: Alt+Ctrl+F1 = 1616), but F-keys set on a plugin
    // button with ISetHotkey did not fire in tests, so they are not offered.
    public const int F1 = 80;
    public const int Default = 369;   // Shift+Q (no Ctrl: holding Ctrl over a button opens ZBrush's own popup)

    public static int BaseCode(Keys k)
    {
        if (k >= Keys.A && k <= Keys.Z) return 'a' + (k - Keys.A);
        if (k >= Keys.D0 && k <= Keys.D9) return '0' + (k - Keys.D0);
        switch (k)
        {
            case Keys.Oemtilde: return '`';
            case Keys.OemMinus: return '-';
            case Keys.Oemplus: return '=';
            case Keys.OemOpenBrackets: return '[';
            case Keys.OemCloseBrackets: return ']';
            case Keys.OemSemicolon: return ';';
            case Keys.OemQuotes: return '\'';
            case Keys.Oemcomma: return ',';
            case Keys.OemPeriod: return '.';
            case Keys.OemQuestion: return '/';
        }
        return 0;
    }

    public static string ModName(bool ctrl, bool shift, bool alt)
    {
        string s = "";
        if (ctrl) s += "Ctrl+";
        if (alt) s += "Alt+";
        if (shift) s += "Shift+";
        return s;
    }

    public static string Name(int c)
    {
        int k = c & 255;
        string key;
        if (k >= F1 && k < F1 + 10) key = "F" + (k - F1 + 1);
        else if (k >= 'a' && k <= 'z') key = ((char)(k - 32)).ToString();
        else if (k > 32 && k < 127) key = ((char)k).ToString();
        else key = "#" + k;
        return ModName((c & 512) != 0, (c & 256) != 0, (c & 1024) != 0) + key;
    }

    public static string Reserved(int c)
    {
        int k = c & 255;
        bool mods = (c & (256 | 512 | 1024)) != 0;
        if (!mods && k >= 'a' && k <= 'z')
            return "✘ 单个字母键在 ZBrush 里大多有用（画笔、切换模式、B+字母选笔刷等），请加上 Ctrl / Alt / Shift。";
        if (!mods && k >= '0' && k <= '9')
            return "✘ 数字键 0–9 被 ZBrush 的笔划/快照等功能占用，请加上 Ctrl / Alt / Shift。";
        if ((c & 512) != 0)
            return "✘ 不能带 Ctrl：鼠标停在按钮上按住 Ctrl 时，ZBrush 会弹出它自己的提示框，把快捷键吃掉。请用 Shift 或 Alt 组合，例如 Shift+Q。";
        if ((c & 512) != 0 && (c & 1024) == 0 && (c & 256) == 0 && (k == 'a' || k == 'i' || k == 'd' || k == 'w' || k == 'f' || k == 'e' || k == 'p' || k == 'b' || k == 'c' || k == 'v' || k == 'x' || k == 'y' || k == 'l'))
            return "✘ Ctrl+" + (char)(k - 32) + " 在雕刻时有固定用途（遮罩、细分、分组、复制粘贴等），请换一个。";
        return null;
    }

    public static int ReadCurrent()
    {
        try
        {
            string t = File.ReadAllText(Path.Combine(Program.Base, "hotkey.txt")).Trim();
            int v; if (int.TryParse(t, out v)) return v;
        }
        catch { }
        return Default;
    }

    // defaults (from a scan of ZBrush 2022 interface items) + hotkeys stored by the user
    public static Dictionary<int, List<string>> LoadUsed()
    {
        Dictionary<int, List<string>> d = new Dictionary<int, List<string>>();
        string f = Path.Combine(Program.Base, "default_hotkeys.txt");
        if (File.Exists(f))
            foreach (string l in File.ReadAllLines(f, Encoding.UTF8))
            {
                string[] p = l.Split('\t');
                int c;
                if (p.Length >= 2 && int.TryParse(p[0], out c) && c > 0) AddUse(d, c, p[1]);
            }
        // ZBrush 2022-2025: user hotkeys under Public\Documents\ZBrushData<ver>
        foreach (string ver in new string[] { "2022", "2023", "2024", "2025", "2026" })
            AddFile(d, @"C:\Users\Public\Documents\ZBrushData" + ver + @"\ZStartup\Hotkeys\StartupHotkeys.txt", "ZBrush " + ver + " 已存快捷键");
        // ZBrush 2026: user hotkeys under %APPDATA%\Maxon\<install name>_<id>\ZStartup\HotKeys, and the
        // defaults in <install>\ZData\HotKeys (installpath.txt in the same Maxon folder names it)
        try
        {
            string maxon = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Maxon");
            if (Directory.Exists(maxon))
                foreach (string dir in Directory.GetDirectories(maxon))
                {
                    string name = Path.GetFileName(dir);
                    int us = name.LastIndexOf('_');
                    if (us > 0) name = name.Substring(0, us);
                    AddFile(d, Path.Combine(dir, @"ZStartup\HotKeys\StartupHotkeys.txt"), name + " 已存快捷键");
                    string ip = Path.Combine(dir, "installpath.txt");
                    if (!File.Exists(ip)) continue;
                    string inst = File.ReadAllText(ip).Trim();
                    if (inst.Length > 0)
                        AddFile(d, Path.Combine(inst, @"ZData\HotKeys\StartupHotkeys.txt"), name + " 默认快捷键");
                }
        }
        catch { }
        return d;
    }

    static void AddFile(Dictionary<int, List<string>> d, string uf, string label)
    {
        try
        {
            if (!File.Exists(uf)) return;
            foreach (string l in File.ReadAllLines(uf, Encoding.UTF8))
            {
                string t = l.Trim();
                if (!t.StartsWith("[")) continue;
                int comma = t.LastIndexOf(',');
                int close = t.IndexOf(']', comma > 0 ? comma : 0);
                if (comma < 0 || close < 0) continue;
                int c;
                if (!int.TryParse(t.Substring(comma + 1, close - comma - 1).Trim(), out c) || c <= 0) continue;
                string path = t.Substring(1, comma - 1);
                if (path.IndexOf("ZBGUIDE", StringComparison.OrdinalIgnoreCase) >= 0 || path.IndexOf("学习指南", StringComparison.Ordinal) >= 0) continue;
                if (c > 65535) continue;  // "Popup+key" entries only work inside a popup
                AddUse(d, c, path + "（" + label + "）");
            }
        }
        catch { }
    }

    static void AddUse(Dictionary<int, List<string>> d, int c, string p)
    {
        List<string> l;
        if (!d.TryGetValue(c, out l)) { l = new List<string>(); d[c] = l; }
        if (!l.Contains(p)) l.Add(p);
    }
}

// ---------------------------------------------------------------- IME-proof hotkey
// A Chinese IME in "中文" mode swallows letter keys (VK_PROCESSKEY), so ZBrush never sees a
// letter hotkey. A low-level keyboard hook sees the key before the IME: when ZBrush is in front
// and the user's hotkey chord is pressed, the key is swallowed and the internal chord
// Ctrl+Alt+Shift+K (the plugin button's real hotkey; IMEs pass Ctrl combos) is sent instead.
//
// Windows silently REMOVES a low-level hook whose callback does not return within
// LowLevelHooksTimeout (a few hundred ms by default). The hook used to live on the tooltip's UI
// thread, which is busy for a moment while the first tooltip loads the knowledge base and
// renders; keys released in that moment timed the hook out, and every later Shift+Q did nothing
// ("only works once"). So the hook now runs on its own thread that does nothing else, the
// callback never touches the disk, and a watchdog re-installs the hook every 2 seconds.
static class KeyHook
{
    delegate IntPtr LLProc(int nCode, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)]
    struct KBD { public uint vk, scan, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public KEYBDINPUT ki; public long pad; }

    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, LLProc fn, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);

    static readonly IntPtr Mine = (IntPtr)0x5A424755;  // dwExtraInfo tag of re-sent keys
    static LLProc proc;          // keep the delegate alive
    static readonly bool debug = File.Exists(Path.Combine(Program.Base, "debug_snap.flag"));
    static IntPtr hook;
    static Control invoker;      // lives on the hook thread; defers work out of the callback
    static volatile int code = Hotkeys.Default;
    static DateTime codeStamp = DateTime.MinValue;
    static bool swallowUp;
    static System.Windows.Forms.Timer release, nudge, watchdog;
    static INPUT[] pendingUp;
    static Point nudgeBack;
    static uint frontPid;
    static bool frontIsZBrush;

    public static void Install(Form f)
    {
        Thread t = new Thread(Run);
        t.IsBackground = true;
        t.Name = "ZBGuide key hook";
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    static void Run()
    {
        try
        {
            invoker = new Control();
            IntPtr unused = invoker.Handle;   // create the window now, on this thread
            ReloadCode();
            proc = Hook;
            Rehook();

            release = new System.Windows.Forms.Timer();
            release.Interval = 300;
            release.Tick += delegate
            {
                release.Stop();
                if (pendingUp != null) SendInput((uint)pendingUp.Length, pendingUp, Marshal.SizeOf(typeof(INPUT)));
                pendingUp = null;
                // The plugin may still be waiting (the key-up can come before its Sleep starts, or wake it
                // without an interface item). A tiny mouse move wakes it with the item under the mouse.
                Point p = Cursor.Position;
                nudgeBack = p;
                SetCursorPos(p.X + 2, p.Y);
                nudge.Start();
            };
            nudge = new System.Windows.Forms.Timer();
            nudge.Interval = 40;
            nudge.Tick += delegate
            {
                nudge.Stop();
                SetCursorPos(nudgeBack.X, nudgeBack.Y);
            };
            watchdog = new System.Windows.Forms.Timer();
            watchdog.Interval = 2000;
            watchdog.Tick += delegate
            {
                ReloadCode();
                // re-install unless a chord is in flight: Windows may have dropped the hook
                if (!swallowUp && pendingUp == null) Rehook();
            };
            watchdog.Start();
            Application.Run();
        }
        catch (Exception e) { Program.Log("key hook thread: " + e); }
    }

    static void Rehook()
    {
        IntPtr h = SetWindowsHookEx(13 /*WH_KEYBOARD_LL*/, proc, GetModuleHandle(null), 0);
        if (h == IntPtr.Zero) { Program.Log("keyboard hook failed: " + Marshal.GetLastWin32Error()); return; }
        IntPtr old = hook;
        hook = h;
        if (old != IntPtr.Zero) UnhookWindowsHookEx(old);
    }

    static void ReloadCode()
    {
        string f = Path.Combine(Program.Base, "hotkey.txt");
        try
        {
            DateTime t = File.Exists(f) ? File.GetLastWriteTimeUtc(f) : DateTime.MinValue;
            if (t == codeStamp) return;
            codeStamp = t;
            code = Hotkeys.ReadCurrent();
        }
        catch { }
    }

    static int VkOf(int c)
    {
        int k = c & 255;
        if (k >= 'a' && k <= 'z') return k - 32;
        if (k >= '0' && k <= '9') return k;
        switch ((char)k)
        {
            case '`': return 0xC0; case '-': return 0xBD; case '=': return 0xBB;
            case '[': return 0xDB; case ']': return 0xDD; case ';': return 0xBA;
            case '\'': return 0xDE; case ',': return 0xBC; case '.': return 0xBE; case '/': return 0xBF;
        }
        return 0;
    }

    // the process name is looked up only when the foreground process changes
    static bool ZBrushInFront()
    {
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        if (pid != frontPid)
        {
            frontPid = pid;
            try { frontIsZBrush = Program.IsZBrush(Process.GetProcessById((int)pid).ProcessName); }
            catch { frontIsZBrush = false; }
        }
        return frontIsZBrush;
    }

    static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

    static IntPtr Hook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            KBD k = (KBD)Marshal.PtrToStructure(lParam, typeof(KBD));
            bool injected = k.extra == Mine;   // only the keys this program re-sends
            int msg = wParam.ToInt32();
            bool keyDown = msg == 0x100 || msg == 0x104;
            bool keyUp = msg == 0x101 || msg == 0x105;
            if (keyDown && debug)
            {
                string line = "key vk=" + k.vk + " flags=" + k.flags + " extra=" + k.extra + " shift=" + Down(0x10) + " ctrl=" + Down(0x11) + " alt=" + Down(0x12) + " code=" + code + " front=" + ZBrushInFront();
                invoker.BeginInvoke(new MethodInvoker(delegate { Program.Log(line); }));
            }
            if (!injected)
            {
                int c = code;
                int vk = VkOf(c);
                if (vk != 0 && k.vk == vk)
                {
                    if (keyUp && swallowUp) { swallowUp = false; return (IntPtr)1; }
                    if (keyDown
                        && Down(0x10) == ((c & 256) != 0)
                        && Down(0x11) == ((c & 512) != 0)
                        && Down(0x12) == ((c & 1024) != 0)
                        && ZBrushInFront())
                    {
                        if (!swallowUp)   // ignore auto-repeat while the key is held
                        {
                            swallowUp = true;
                            invoker.BeginInvoke(new MethodInvoker(Resend));
                        }
                        return (IntPtr)1;
                    }
                }
            }
        }
        return CallNextHookEx(hook, nCode, wParam, lParam);
    }

    static INPUT Key(int vk, bool up)
    {
        INPUT i = new INPUT();
        i.type = 1;
        i.ki.wVk = (ushort)vk;
        i.ki.wScan = (ushort)MapVirtualKey((uint)vk, 0);
        i.ki.dwFlags = up ? 2u : 0u;
        i.ki.extra = Mine;
        return i;
    }

    public const int Internal = 1899;   // Ctrl+Alt+Shift+K: the plugin button's real ZBrush hotkey

    static void Resend()
    {
        // Send the internal chord: IMEs do not process Ctrl combinations, so ZBrush always gets it.
        // Pressing extra keys also stops the IME from treating the user's Shift tap as "switch 中/英".
        int ivk = VkOf(Internal);
        // always press all three: the user may let go of a modifier at any moment
        List<int> mods = new List<int>();
        mods.Add(0xA2); mods.Add(0xA4); mods.Add(0xA0);
        List<INPUT> down = new List<INPUT>();
        foreach (int m in mods) down.Add(Key(m, false));
        down.Add(Key(ivk, false));
        SendInput((uint)down.Count, down.ToArray(), Marshal.SizeOf(typeof(INPUT)));
        // release a little later: the plugin waits for the key-up, which must come after its script runs
        List<INPUT> up = new List<INPUT>();
        up.Add(Key(ivk, true));
        for (int i = mods.Count - 1; i >= 0; i--) up.Add(Key(mods[i], true));
        pendingUp = up.ToArray();
        release.Stop();
        release.Start();
    }
}
