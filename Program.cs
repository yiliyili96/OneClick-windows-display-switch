using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class Switcher : Form
{
    private static readonly Color Ink = Color.FromArgb(51, 39, 62);
    private static readonly Color Cream = Color.FromArgb(250, 245, 235);
    private static readonly string Preference = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScreenSwitch", "monitor.txt");
    private readonly ComboBox monitors = new ComboBox();
    private readonly Label status = new Label();
    private readonly Button identify = new Button();
    private readonly ModeCard single = new ModeCard("只在 1 上显示", false);
    private readonly ModeCard extend = new ModeCard("扩展显示器", true);
    private readonly NotifyIcon tray = new NotifyIcon();
    private readonly Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    private readonly ContextMenuStrip menu = new ContextMenuStrip();
    private readonly ToolStripMenuItem toggle = new ToolStripMenuItem("切换显示模式");
    private string selected;
    private bool busy, refreshing, quit;

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--probe"))
        {
            try
            {
                Display.CheckAbi();
                foreach (var monitor in Display.Active())
                {
                    Display.Single(monitor.Id, validateOnly: true);
                    Console.WriteLine(monitor.Source + " single-display validation passed");
                }
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var window = new Switcher()) Application.Run(window);
        return 0;
    }

    private Switcher()
    {
        Text = "屏幕切换";
        Icon = appIcon;
        BackColor = Cream;
        ForeColor = Ink;
        Font = new Font("Microsoft YaHei UI", 10);
        ClientSize = new Size(520, 354);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var title = new Label { Text = "屏幕切换", Font = new Font(Font.FontFamily, 23, FontStyle.Bold) };
        title.SetBounds(24, 18, 450, 49);
        status.SetBounds(25, 70, 467, 43);
        single.SetBounds(24, 118, 230, 139);
        extend.SetBounds(266, 118, 230, 139);
        var label = new Label { Text = "要保留的 Windows 1 号屏" };
        label.SetBounds(25, 270, 455, 24);
        monitors.SetBounds(25, 300, 354, 29);
        monitors.DropDownStyle = ComboBoxStyle.DropDownList;
        monitors.AccessibleName = label.Text;
        identify.SetBounds(388, 298, 108, 34);
        identify.Text = "识别屏幕";
        Controls.AddRange(new Control[] { title, status, single, extend, label, monitors, identify });

        single.Click += async (s, e) => await SwitchAsync(false);
        extend.Click += async (s, e) => await SwitchAsync(true);
        identify.Click += (s, e) => Identify();
        monitors.SelectedIndexChanged += (s, e) =>
        {
            if (refreshing || monitors.SelectedItem == null) return;
            selected = ((Display.Monitor)monitors.SelectedItem).Id;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Preference));
                File.WriteAllText(Preference, selected);
                RefreshState();
            }
            catch (Exception) { status.Text = "本次选择有效，但无法保存屏幕设置。"; }
        };

        tray.Icon = Icon;
        tray.Text = Text;
        tray.ContextMenuStrip = menu;
        menu.Items.Add("打开窗口", null, (s, e) => Reveal());
        menu.Items.Add(toggle);
        toggle.Click += async (s, e) => await ToggleAsync();
        menu.Items.Add("退出", null, (s, e) => { quit = true; Close(); });
        tray.MouseClick += async (s, e) => { if (e.Button == MouseButtons.Left) await ToggleAsync(); };
        Shown += (s, e) =>
        {
            try { if (File.Exists(Preference)) selected = File.ReadAllText(Preference).Trim(); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            tray.Visible = true;
            RefreshState();
        };
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        FormClosed += (s, e) =>
        {
            SystemEvents.DisplaySettingsChanged -= DisplayChanged;
            tray.Dispose();
            menu.Dispose();
            appIcon.Dispose();
        };
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!quit && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
        base.OnFormClosing(e);
    }

    private void Reveal() { Show(); WindowState = FormWindowState.Normal; Activate(); }

    private void DisplayChanged(object sender, EventArgs e)
    {
        if (IsHandleCreated && !IsDisposed)
        {
            try { BeginInvoke(new Action(() => { if (!busy && !IsDisposed) RefreshState(); })); }
            catch (InvalidOperationException) { }
        }
    }

    private void RefreshState(Display.Monitor[] active = null)
    {
        try
        {
            active = active ?? Display.Active();
            int count = active.Select(item => item.Source).Distinct().Count();
            refreshing = true;
            monitors.Items.Clear();
            monitors.Items.AddRange(active.Where(item => !string.IsNullOrWhiteSpace(item.Id)).ToArray());
            monitors.SelectedItem = monitors.Items.Cast<Display.Monitor>().FirstOrDefault(item => item.Id == selected);
            refreshing = false;
            single.Selected = active.Length == 1 && active[0].Id == selected;
            extend.Selected = count > 1;
            status.Text = monitors.SelectedIndex < 0
                ? "首次使用时，请识别并选择 Windows 里的 1 号屏。"
                : "当前模式  ·  " + (count > 1 ? "扩展显示" : active.Length > 1 ? "复制显示" : "单屏显示");
            single.Invalidate();
            extend.Invalidate();
        }
        catch (Exception ex) { status.Text = "无法读取显示状态。 " + ex.Message; }
    }

    private void Identify()
    {
        foreach (var screen in Screen.AllScreens)
        {
            var area = screen.WorkingArea;
            var overlay = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual, TopMost = true, BackColor = Ink,
                Bounds = new Rectangle(area.Left + 24, area.Top + 24, 280, 70) };
            overlay.Controls.Add(new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Cream, Font = Font, Text = "屏幕切换  ·  " + screen.DeviceName.Replace(@"\\.\", "") });
            var timer = new Timer { Interval = 3500 };
            timer.Tick += (s, e) => { timer.Stop(); overlay.Close(); };
            overlay.FormClosed += (s, e) => timer.Dispose();
            overlay.Show(this);
            timer.Start();
        }
    }

    private async Task ToggleAsync()
    {
        if (busy) return;
        if (string.IsNullOrEmpty(selected)) { Reveal(); return; }
        try
        {
            var active = Display.Active();
            await SwitchAsync(active.Length == 1 && active[0].Id == selected);
        }
        catch (Exception ex) { Reveal(); status.Text = "无法读取显示状态。 " + ex.Message; }
    }

    private async Task SwitchAsync(bool expanding)
    {
        if (busy) return;
        if (!expanding && string.IsNullOrEmpty(selected))
        {
            Reveal();
            status.Text = "请先识别并选择 Windows 里的 1 号屏。";
            return;
        }
        busy = true;
        single.Enabled = extend.Enabled = identify.Enabled = monitors.Enabled = toggle.Enabled = false;
        status.Text = "正在切换…";
        string id = selected;
        try
        {
            var verified = await Task.Run(() =>
            {
                if (expanding) Display.Extend(); else Display.Single(id);
                var active = Display.Active();
                if (expanding ? active.Select(item => item.Source).Distinct().Count() < 2
                    : active.Length != 1 || active[0].Id != id)
                    throw new InvalidOperationException("Windows 未确认目标模式，请检查显示器连接。");
                return active;
            });
            if (!IsDisposed) RefreshState(verified);
        }
        catch (Exception ex)
        {
            if (!IsDisposed) { RefreshState(); Reveal(); status.Text = "切换未完成。 " + ex.Message; }
        }
        finally
        {
            busy = false;
            if (!IsDisposed) single.Enabled = extend.Enabled = identify.Enabled = monitors.Enabled = toggle.Enabled = true;
        }
    }

    private sealed class ModeCard : Button
    {
        private readonly bool dual;
        public bool Selected;
        public ModeCard(string text, bool dual)
        {
            Text = text;
            this.dual = dual;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Cream);
            float scale = Width / 230f;
            g.ScaleTransform(scale, scale);
            bool hover = ClientRectangle.Contains(PointToClient(MousePosition));
            Tile(g, 1, 4, 228, 134, 21, Color.FromArgb(227, 213, 192));
            Tile(g, 1, 1, 228, 133, 21, Selected ? Color.FromArgb(241, 224, 191)
                : hover ? Color.FromArgb(250, 234, 213) : Color.FromArgb(255, 252, 246));
            if (dual) DrawScreen(g, 117, 24, Color.FromArgb(229, 170, 126));
            DrawScreen(g, dual ? 55 : 80, dual ? 38 : 29, Color.FromArgb(165, 140, 202));
            TextRenderer.DrawText(g, Text, Font, new Rectangle(8, 99, 214, 30), Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (Selected) Tile(g, 202, 13, 11, 11, 5, Color.FromArgb(158, 112, 54));
            g.ResetTransform();
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -8, -8));
        }

        private static void DrawScreen(Graphics g, int x, int y, Color color)
        {
            Tile(g, x + 31, y + 36, 9, 16, 3, Ink);
            Tile(g, x + 22, y + 49, 28, 5, 2, Ink);
            Tile(g, x, y, 70, 43, 10, Ink);
            Tile(g, x + 4, y + 4, 62, 33, 7, color);
            Tile(g, x + 13, y + 10, 20, 4, 2, Color.FromArgb(190, Color.White));
            Tile(g, x + 42, y + 19, 4, 5, 2, Ink);
            Tile(g, x + 51, y + 19, 4, 5, 2, Ink);
        }

        private static void Tile(Graphics g, int x, int y, int w, int h, int r, Color color)
        {
            using (var path = new GraphicsPath())
            using (var brush = new SolidBrush(color))
            {
                int d = r * 2;
                path.AddArc(x, y, d, d, 180, 90);
                path.AddArc(x + w - d, y, d, d, 270, 90);
                path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                path.AddArc(x, y + h - d, d, d, 90, 90);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
        }
    }
}
