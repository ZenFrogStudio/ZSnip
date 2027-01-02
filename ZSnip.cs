// ZSnip: one button that records to a WAV file, either what Windows is playing
// (Output) or what comes in from the microphone or line in (Input). It always uses
// the device that Windows has set as the default.
//
// Output uses WASAPI loopback, the Windows feature that copies the sound on its way
// to your speakers. No driver or cable is involved, and nothing needs to be installed.
//
// To build, run build.cmd. It uses the compiler that comes with Windows.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("ZSnip")]
[assembly: AssemblyDescription("Records what Windows is playing, or your microphone, to a WAV file")]
[assembly: AssemblyProduct("ZSnip")]
[assembly: AssemblyCompany("Z3n")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Z3n")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]

namespace ZSnip
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            // Sharp at any display size, on any monitor.
            try { if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware(); }
            catch (EntryPointNotFoundException) { SetProcessDPIAware(); }

            bool first;
            using (var only = new Mutex(true, "ZSnip.SingleInstance", out first))
            {
                if (!first)
                {
                    MessageBox.Show("ZSnip is already open.", "ZSnip");
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }

    // ---------------------------------------------------------------- look

    static class Theme
    {
        public static readonly Color Back = Color.FromArgb(20, 23, 27);
        public static readonly Color Card = Color.FromArgb(30, 34, 40);
        public static readonly Color CardHot = Color.FromArgb(36, 41, 48);
        public static readonly Color Fill = Color.FromArgb(43, 49, 57);
        public static readonly Color FillHot = Color.FromArgb(54, 61, 71);
        public static readonly Color Picked = Color.FromArgb(70, 79, 91);
        public static readonly Color Text = Color.FromArgb(241, 243, 245);
        public static readonly Color Dim = Color.FromArgb(163, 171, 181);
        public static readonly Color Faint = Color.FromArgb(62, 70, 80);
        public static readonly Color Teal = Color.FromArgb(26, 126, 148);
        public static readonly Color TealHot = Color.FromArgb(32, 146, 171);
        public static readonly Color TealLight = Color.FromArgb(86, 194, 216);
        public static readonly Color Red = Color.FromArgb(214, 40, 44);
        public static readonly Color RedLight = Color.FromArgb(255, 92, 84);
        public static readonly Color Amber = Color.FromArgb(255, 184, 92);

        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

        // Sizes are in real pixels, so Windows never rescales them.
        public static Font Font(string family, int pixels)
        {
            string key = family + pixels;
            Font font;
            if (!fonts.TryGetValue(key, out font)) fonts[key] = font = new Font(family, Math.Max(8, pixels), FontStyle.Regular, GraphicsUnit.Pixel);
            return font;
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Box(Graphics g, RectangleF r, float radius, Color color)
        {
            using (var path = Round(r, radius)) using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
        }

        public static void Outline(Graphics g, RectangleF r, float radius, Color color, float width)
        {
            r.Inflate(-width / 2, -width / 2);
            using (var path = Round(r, radius)) using (var pen = new Pen(color, width)) g.DrawPath(pen, path);
        }

        public static void Write(Graphics g, string text, Font font, Color color, Rectangle r, TextFormatFlags how)
        {
            TextRenderer.DrawText(g, text, font, r, color, how | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }
    }

    // Icons are drawn on a 20 by 20 grid, so they stay sharp at any size.
    static class Icons
    {
        public static void Folder(Graphics g, RectangleF r, Color color)
        {
            Draw(g, r, color, delegate(Pen pen, Brush brush)
            {
                g.DrawPolygon(pen, new[] { P(2.5f, 4.5f), P(7.5f, 4.5f), P(9.5f, 7), P(17.5f, 7), P(17.5f, 16), P(2.5f, 16) });
            });
        }

        public static void Speaker(Graphics g, RectangleF r, Color color)
        {
            Draw(g, r, color, delegate(Pen pen, Brush brush)
            {
                g.FillPolygon(brush, new[] { P(2.5f, 7.5f), P(5.5f, 7.5f), P(10, 3.5f), P(10, 16.5f), P(5.5f, 12.5f), P(2.5f, 12.5f) });
                g.DrawArc(pen, 8, 6.5f, 7, 7, -50, 100);
                g.DrawArc(pen, 6.5f, 3.5f, 13, 13, -50, 100);
            });
        }

        public static void Microphone(Graphics g, RectangleF r, Color color)
        {
            Draw(g, r, color, delegate(Pen pen, Brush brush)
            {
                using (var body = Theme.Round(new RectangleF(7, 2, 6, 10.5f), 3)) g.FillPath(brush, body);
                g.DrawArc(pen, 4.5f, 4, 11, 11, 0, 180);
                g.DrawLine(pen, 10, 15, 10, 18);
            });
        }

        public static void Play(Graphics g, RectangleF r, Color color)
        {
            Draw(g, r, color, delegate(Pen pen, Brush brush)
            {
                var triangle = new[] { P(6.5f, 4.5f), P(15.5f, 10), P(6.5f, 15.5f) };
                g.FillPolygon(brush, triangle);
                g.DrawPolygon(pen, triangle);
            });
        }

        static PointF P(float x, float y) { return new PointF(x, y); }

        static void Draw(Graphics g, RectangleF r, Color color, Action<Pen, Brush> draw)
        {
            GraphicsState before = g.Save();
            g.TranslateTransform(r.X, r.Y);
            g.ScaleTransform(r.Width / 20, r.Height / 20);
            using (var pen = new Pen(color, 1.6f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var brush = new SolidBrush(color)) draw(pen, brush);
            g.Restore(before);
        }
    }

    // Something you can click or reach with Tab. It draws itself completely.
    abstract class Widget : Control
    {
        public static bool ByKeyboard;   // the focus ring only shows for people using the keyboard

        public float Zoom = 1;
        public Color Surface = Theme.Back;
        protected bool Hot, Pressed;

        protected Widget()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected int S(float value) { return (int)Math.Round(value * Zoom); }

        protected abstract void Draw(Graphics g);
        protected virtual float RingRadius { get { return S(12); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Surface);
            Theme.Smooth(e.Graphics);
            Draw(e.Graphics);
            if (Focused && ByKeyboard) Theme.Outline(e.Graphics, ClientRectangle, RingRadius, Theme.TealLight, S(2));
        }

        protected override void OnMouseEnter(EventArgs e) { Hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { Hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            ByKeyboard = false;
            Pressed = true;
            Focus();
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            Pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        // A held key counts once, so it can't start and stop over and over.
        protected override void WndProc(ref Message m)
        {
            const int KeyDownMessage = 0x0100;
            if (m.Msg == KeyDownMessage && (m.LParam.ToInt64() & 0x40000000) != 0 && (m.WParam.ToInt64() == (int)Keys.Space || m.WParam.ToInt64() == (int)Keys.Enter)) return;
            base.WndProc(ref m);
        }

        protected override void OnClick(EventArgs e)
        {
            var mouse = e as MouseEventArgs;
            if (mouse == null || mouse.Button == MouseButtons.Left) base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Modifiers == Keys.None && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                e.Handled = e.SuppressKeyPress = true;
                OnClick(EventArgs.Empty);
            }
            base.OnKeyDown(e);
        }
    }

    // The whole card is the button, so it's hard to miss.
    sealed class FolderCard : Widget
    {
        string folder;

        public string Folder
        {
            set
            {
                folder = value;
                AccessibleName = value == null ? "Choose the folder to save to" : "Saving to " + value + ". Change folder";
                Invalidate();
            }
        }

        protected override void Draw(Graphics g)
        {
            Theme.Box(g, ClientRectangle, S(12), Hot ? Theme.CardHot : Theme.Card);
            Theme.Box(g, new RectangleF(S(12), S(12), S(40), S(40)), S(10), Theme.Fill);
            Icons.Folder(g, new RectangleF(S(22), S(22), S(20), S(20)), Theme.TealLight);

            var pill = new Rectangle(Width - S(96), S(16), S(84), S(32));
            bool chosen = folder != null;
            Theme.Box(g, pill, S(16), chosen ? (Hot ? Theme.FillHot : Theme.Fill) : (Hot ? Theme.TealHot : Theme.Teal));
            Theme.Write(g, chosen ? "Change" : "Choose", Theme.Font("Segoe UI Semibold", S(13)), chosen ? Theme.Text : Color.White, pill, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int left = S(64), width = pill.Left - S(12) - left;
            Theme.Write(g, "Save to", Theme.Font("Segoe UI", S(12)), Theme.Dim, new Rectangle(left, S(11), width, S(18)), TextFormatFlags.VerticalCenter);
            Theme.Write(g, folder ?? "No folder chosen", Theme.Font("Segoe UI Semibold", S(14)), Theme.Text, new Rectangle(left, S(30), width, S(22)), TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis);
        }
    }

    // One pill with two halves: Output or Input.
    sealed class SourceSwitch : Widget
    {
        bool input;
        public event EventHandler Changed;

        public bool Input
        {
            get { return input; }
            set
            {
                if (input == value) return;
                input = value;
                Describe();
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
        }

        public SourceSwitch()
        {
            AccessibleRole = AccessibleRole.RadioButton;
            Describe();
        }

        void Describe() { AccessibleName = input ? "Recording the input. Switch to output" : "Recording the output. Switch to input"; }

        protected override float RingRadius { get { return Height / 2f; } }

        protected override void Draw(Graphics g)
        {
            Theme.Box(g, ClientRectangle, Height / 2f, Theme.Back);
            Half(g, false, "Output");
            Half(g, true, "Input");
        }

        void Half(Graphics g, bool right, string label)
        {
            int pad = S(4), half = Width / 2;
            var r = new Rectangle(right ? half : pad, pad, half - pad, Height - 2 * pad);
            bool on = input == right;
            if (on) Theme.Box(g, r, r.Height / 2f, Enabled ? Theme.Picked : Theme.Fill);
            Color color = !Enabled ? (on ? Theme.Dim : Theme.Faint) : on ? Theme.Text : Theme.Dim;

            Font font = Theme.Font("Segoe UI Semibold", S(14));
            int text = TextRenderer.MeasureText(g, label, font, Size.Empty, TextFormatFlags.NoPadding).Width, icon = S(18), gap = S(8);
            int x = r.X + (r.Width - icon - gap - text) / 2;
            var box = new RectangleF(x, r.Y + (r.Height - icon) / 2f, icon, icon);
            if (right) Icons.Microphone(g, box, color); else Icons.Speaker(g, box, color);
            Theme.Write(g, label, font, color, new Rectangle(x + icon + gap, r.Y, text + S(4), r.Height), TextFormatFlags.VerticalCenter);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) Input = e.X >= Width / 2;
        }

        protected override bool IsInputKey(Keys key) { return key == Keys.Left || key == Keys.Right || base.IsInputKey(key); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Modifiers != Keys.None) base.OnKeyDown(e);
            else if (e.KeyCode == Keys.Left) Input = false;
            else if (e.KeyCode == Keys.Right) Input = true;
            else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) Input = !Input;
            else base.OnKeyDown(e);
        }
    }

    // A setting that is on or off. The whole card is the button.
    sealed class Toggle : Widget
    {
        readonly string label, spoken;
        bool on;
        public event EventHandler Changed;

        public bool On
        {
            get { return on; }
            set
            {
                if (on == value) return;
                on = value;
                Describe();
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
        }

        public Toggle(string label, string spoken)
        {
            this.label = label;
            this.spoken = spoken;
            AccessibleRole = AccessibleRole.CheckButton;
            Click += delegate { On = !On; };
            Describe();
        }

        void Describe() { AccessibleName = spoken + (on ? ". On" : ". Off"); }

        protected override void Draw(Graphics g)
        {
            Theme.Box(g, ClientRectangle, S(12), Hot && Enabled ? Theme.CardHot : Theme.Card);
            Theme.Write(g, label, Theme.Font("Segoe UI Semibold", S(13)), Enabled ? Theme.Text : Theme.Dim, new Rectangle(S(16), 0, Width - S(72), Height), TextFormatFlags.VerticalCenter);

            var track = new RectangleF(Width - S(50), (Height - S(20)) / 2f, S(36), S(20));
            Theme.Box(g, track, track.Height / 2, on ? (Enabled ? Theme.Teal : Theme.Picked) : Theme.Fill);
            float knob = S(14), gap = (track.Height - knob) / 2;
            var dot = new RectangleF(on ? track.Right - gap - knob : track.X + gap, track.Y + gap, knob, knob);
            using (var brush = new SolidBrush(on && Enabled ? Color.White : Theme.Dim)) g.FillEllipse(brush, dot);
        }
    }

    sealed class RecordButton : Widget
    {
        bool recording;
        double level;

        public bool Recording
        {
            set { recording = value; level = 0; AccessibleName = value ? "Stop recording" : "Record"; Invalidate(); }
        }

        public double Level { set { level = value; Invalidate(); } }

        protected override float RingRadius { get { return Width / 2f; } }

        protected override void Draw(Graphics g)
        {
            float size = Width, line = S(4), inset = S(2);
            var ring = new RectangleF(inset, inset, size - 2 * inset, size - 2 * inset);
            Color edge = recording ? Color.FromArgb(90 + (int)(165 * level), Theme.RedLight) : Hot ? Theme.Picked : Theme.Fill;
            Theme.Outline(g, ring, size, edge, line);

            float inner = recording ? S(30) : S(Pressed ? 54 : 58);
            var r = new RectangleF((size - inner) / 2, (size - inner) / 2, inner, inner);
            using (var brush = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Hot ? Color.FromArgb(255, 116, 108) : Theme.RedLight, Theme.Red, 90f))
                if (!recording) g.FillEllipse(brush, r);
                else using (var path = Theme.Round(r, S(7))) g.FillPath(brush, path);
        }
    }

    // A round button with one icon.
    sealed class IconButton : Widget
    {
        readonly Action<Graphics, RectangleF, Color> icon;
        public IconButton(string name, Action<Graphics, RectangleF, Color> icon) { AccessibleName = name; this.icon = icon; }

        protected override float RingRadius { get { return Width / 2f; } }

        protected override void Draw(Graphics g)
        {
            Theme.Box(g, ClientRectangle, Width / 2f, Hot ? Theme.FillHot : Theme.Fill);
            float size = S(20);
            icon(g, new RectangleF((Width - size) / 2, (Height - size) / 2, size, size), Theme.Text);
        }
    }

    // ---------------------------------------------------------------- window

    // Positions are written for a screen at 100% and multiplied by the real scale in
    // Arrange. Windows Forms' own scaling is off, because at 150% it stretched some
    // parts twice.
    sealed class MainForm : Form
    {
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window, int id);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window, out Edges edges);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int what, ref int value, int size);

        [StructLayout(LayoutKind.Sequential)]
        struct Edges { public int Left, Top, Right, Bottom; }

        const int HotKeyMessage = 0x0312, DpiChangedMessage = 0x02E0;
        const int HotKeyId = 1;
        const uint Alt = 1, Ctrl = 2, Shift = 4, NoRepeat = 0x4000;
        const int WindowWidth = 420, ShortHeight = 550, TallHeight = 626;   // taller once there is a clip to show

        readonly FolderCard folderCard = new FolderCard();
        readonly TextBox name = new TextBox();
        readonly Toggle highRes = new Toggle("24-bit / 96 kHz", "Record in 24-bit, 96 kilohertz");
        readonly Toggle full = new Toggle("Full volume", "Raise quiet recordings to full volume");
        readonly SourceSwitch source = new SourceSwitch();
        readonly RecordButton record = new RecordButton();
        readonly IconButton play = new IconButton("Play the last recording", Icons.Play);
        readonly IconButton show = new IconButton("Show the last recording in its folder", Icons.Folder);
        readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer();
        readonly double[] levels = new double[68];

        readonly Settings settings = Settings.Load();
        LoopbackRecorder recorder;
        string savedPath, savedQuality;
        TimeSpan savedLength;
        bool lastIsUntitled;
        Thread saver;        // the newest save; each one waits for the one before it
        int saving;
        string heldNote;     // a problem with one clip that came up while the next was recording
        bool choosing;
        bool refit;
        string hotKeyName = "";
        string status = "";
        Color statusColor = Theme.Dim;
        float zoom = 1;
        Rectangle nameBox, stage, time, wave, action, message, clip;

        public MainForm()
        {
            Text = "ZSnip 1.3";
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Back;
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            folderCard.Click += delegate { ChooseFolder(); };

            name.BorderStyle = BorderStyle.None;
            name.BackColor = Theme.Card;
            name.ForeColor = Theme.Text;
            name.Text = settings.Name;
            name.AccessibleName = "Name for this recording";
            name.Enter += delegate { Invalidate(nameBox); };
            name.Leave += delegate { Invalidate(nameBox); NameLastClip(); };
            name.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                record.Focus();   // leaving the box is what applies the name
            };

            source.Input = settings.Input;
            source.Changed += delegate { settings.Input = source.Input; settings.Save(); ShowIdle(null); };
            highRes.On = settings.HighRes;
            highRes.Changed += delegate { settings.HighRes = highRes.On; settings.Save(); };
            full.On = settings.Full;
            full.Changed += delegate { settings.Full = full.On; settings.Save(); };
            record.Click += delegate { StartOrStop(); };
            play.Click += delegate { OpenSaved(); };
            show.Click += delegate { ShowInFolder(); };
            play.Visible = show.Visible = false;
            source.Surface = record.Surface = play.Surface = show.Surface = Theme.Card;
            Controls.AddRange(new Control[] { folderCard, name, highRes, full, source, record, play, show });

            clock.Interval = 50;
            clock.Tick += delegate { Tick(); };

            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) zoom = g.DpiX / 96f;
            Arrange();
            ShowFolder();
            ShowIdle(null);
            ActiveControl = record;
        }

        // ---- layout

        int S(float value) { return (int)Math.Round(value * zoom); }
        Rectangle At(float x, float y, float width, float height) { return new Rectangle(S(x), S(y), S(width), S(height)); }

        void Arrange()
        {
            int height = savedPath == null ? ShortHeight : TallHeight;
            Rectangle desk = (IsHandleCreated ? Screen.FromHandle(Handle) : Screen.PrimaryScreen).WorkingArea;
            zoom = Math.Max(0.75f, Math.Min(zoom, desk.Height / (TallHeight + 40f)));   // always fits on the screen

            FitWindow(S(WindowWidth), S(height));
            nameBox = At(20, 96, 380, 44);
            stage = At(20, 208, 380, 322);
            time = At(36, 266, 348, 60);
            wave = At(40, 330, 340, 44);
            action = At(36, 466, 348, 20);
            message = At(32, 488, 356, 40);
            clip = At(20, 542, 380, 64);

            foreach (Control c in Controls)
            {
                var widget = c as Widget;
                if (widget != null) widget.Zoom = zoom;
            }
            folderCard.Bounds = At(20, 20, 380, 64);
            highRes.Bounds = At(20, 152, 184, 44);
            full.Bounds = At(216, 152, 184, 44);
            source.Bounds = At(98, 222, 224, 40);
            record.Bounds = new Rectangle(S(172), S(386), S(76), S(76));
            play.Bounds = new Rectangle(S(32), S(554), S(40), S(40));
            show.Bounds = new Rectangle(S(348), S(554), S(40), S(40));
            name.Font = Theme.Font("Segoe UI", S(15));
            name.SetBounds(S(88), nameBox.Y + (nameBox.Height - name.Height) / 2, S(296), name.Height);
            Invalidate(true);
        }

        void FitWindow(int width, int height)
        {
            if (WindowState == FormWindowState.Minimized)   // no size to work with until it's back
            {
                refit = true;
                return;
            }
            ClientSize = new Size(width, height);
            if (!IsHandleCreated) return;
            Edges real;   // the frame can be a different thickness on another monitor
            if (GetClientRect(Handle, out real) && (real.Right != width || real.Bottom != height)) Size = new Size(Width + width - real.Right, Height + height - real.Bottom);
            Rectangle desk = Screen.FromHandle(Handle).WorkingArea;
            if (Bottom > desk.Bottom) Top = Math.Max(desk.Top, desk.Bottom - Height);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!refit || WindowState != FormWindowState.Normal) return;
            refit = false;
            BeginInvoke(new MethodInvoker(Arrange));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Arrange();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Smooth(g);
            const TextFormatFlags Middle = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;

            Theme.Box(g, nameBox, S(12), Theme.Card);
            if (name.Focused) Theme.Outline(g, nameBox, S(12), Theme.Teal, S(2));
            Theme.Write(g, "Name", Theme.Font("Segoe UI", S(13)), Theme.Dim, new Rectangle(S(36), nameBox.Y, S(48), nameBox.Height), TextFormatFlags.VerticalCenter);

            Theme.Box(g, stage, S(12), Theme.Card);
            bool on = recorder != null;
            TimeSpan length = on ? recorder.Duration : TimeSpan.Zero;
            Theme.Write(g, Clock(length), Theme.Font("Segoe UI Semilight", S(46)), on ? Theme.Text : Theme.Dim, time, Middle);
            DrawWave(g, on);
            Theme.Write(g, on ? "Stop" : "Record", Theme.Font("Segoe UI Semibold", S(14)), Theme.Text, action, Middle);
            Theme.Write(g, status, Theme.Font("Segoe UI", S(13)), statusColor, message, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);

            if (savedPath == null) return;
            Theme.Box(g, clip, S(12), Theme.Card);
            int left = S(84), width = S(348 - 12) - left;
            Theme.Write(g, Path.GetFileName(savedPath), Theme.Font("Segoe UI Semibold", S(13)), Theme.Text, new Rectangle(left, clip.Y + S(12), width, S(20)), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            Theme.Write(g, Clock(savedLength) + "  \u00B7  " + savedQuality, Theme.Font("Segoe UI", S(12)), Theme.Dim, new Rectangle(left, clip.Y + S(33), width, S(18)), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        // The last few seconds of sound, newest on the right.
        void DrawWave(Graphics g, bool on)
        {
            float step = wave.Width / (float)levels.Length, bar = step * 0.6f;
            using (var quiet = new SolidBrush(Theme.Faint)) using (var loud = new SolidBrush(Theme.TealLight))
                for (int i = 0; i < levels.Length; i++)
                {
                    float height = Math.Max(bar, (float)levels[i] * wave.Height);
                    using (var path = Theme.Round(new RectangleF(wave.X + i * step + (step - bar) / 2, wave.Y + (wave.Height - height) / 2, bar, height), bar / 2))
                        g.FillPath(on && levels[i] > 0 ? loud : quiet, path);
                }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Widget.ByKeyboard = false;
            if (nameBox.Contains(e.Location)) name.Focus(); else record.Focus();
            base.OnMouseDown(e);
        }

        protected override bool ProcessDialogKey(Keys key)
        {
            if ((key & Keys.KeyCode) == Keys.Tab) Widget.ByKeyboard = true;
            return base.ProcessDialogKey(key);
        }

        // ---- window messages

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1, caption = ColorTranslator.ToWin32(Theme.Back);
                DwmSetWindowAttribute(Handle, 20, ref dark, 4);       // dark title bar
                DwmSetWindowAttribute(Handle, 35, ref caption, 4);    // in the window's own color
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            try
            {
                uint dpi = GetDpiForWindow(Handle);
                if (dpi > 0) zoom = dpi / 96f;
            }
            catch (EntryPointNotFoundException) { }

            if (RegisterHotKey(Handle, HotKeyId, Ctrl | Alt | NoRepeat, (uint)Keys.R)) hotKeyName = "Ctrl+Alt+R";
            else if (RegisterHotKey(Handle, HotKeyId, Ctrl | Shift | NoRepeat, (uint)Keys.F9)) hotKeyName = "Ctrl+Shift+F9";
            if (recorder == null) ShowIdle(null);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            UnregisterHotKey(Handle, HotKeyId);
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == DpiChangedMessage)   // moved to a monitor with a different scale
            {
                var suggested = (Edges)Marshal.PtrToStructure(m.LParam, typeof(Edges));
                zoom = ((int)m.WParam.ToInt64() & 0xFFFF) / 96f;
                if (WindowState == FormWindowState.Normal) Bounds = Rectangle.FromLTRB(suggested.Left, suggested.Top, suggested.Right, suggested.Bottom);
                Arrange();
                return;
            }
            if (m.Msg == HotKeyMessage && m.WParam.ToInt32() == HotKeyId) StartOrStop();
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (recorder != null) StopRecording();
            settings.Name = name.Text;
            settings.Save();
            if (e.CloseReason == CloseReason.WindowsShutDown && saver != null) saver.Join();   // Windows ends the app soon after this
            base.OnFormClosing(e);
        }

        // ---- recording

        void StartOrStop()
        {
            if (recorder != null) StopRecording();
            else if (!choosing && (settings.Folder != null || ChooseFolder())) StartRecording();
        }

        void StartRecording()
        {
            string temp;
            try
            {
                Directory.CreateDirectory(settings.Folder);
                temp = Path.Combine(settings.Folder, "recording-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture) + ".wav");
            }
            catch (Exception ex)
            {
                ShowIdle("Can't use that folder: " + ex.Message);
                return;
            }

            var next = new LoopbackRecorder();
            string problem = next.Start(temp, settings.Input, settings.HighRes);
            if (problem != null)
            {
                ShowIdle(problem);
                return;
            }
            recorder = next;
            Array.Clear(levels, 0, levels.Length);
            record.Recording = true;
            if (ActiveControl == source || ActiveControl == highRes) ActiveControl = record;   // or Space would land on the next switch
            source.Enabled = highRes.Enabled = false;
            clock.Start();
            Tick();
            Invalidate();
        }

        void StopRecording()
        {
            clock.Stop();
            LoopbackRecorder done = recorder;
            recorder = null;
            done.Stop();
            source.Enabled = highRes.Enabled = true;
            record.Recording = false;
            Array.Clear(levels, 0, levels.Length);

            if (done.Duration == TimeSpan.Zero)
            {
                Files.TryDelete(done.FilePath);
                ShowIdle(Join(heldNote, done.Error ?? (done.FromInput ? "No sound came in, so nothing was saved." : "Nothing was playing, so nothing was saved.")));
                heldNote = null;
                return;
            }

            Save(done);
        }

        // Runs on its own thread, so the next recording can start right away and a long
        // clip doesn't freeze the window. If the window closes, the save still finishes.
        void Save(LoopbackRecorder done)
        {
            string folder = settings.Folder, title = name.Text;
            bool fullVolume = settings.Full;
            DateTime when = DateTime.Now;
            Thread before = saver;
            saving++;
            ShowIdle(null);
            Say("Saving", Theme.Dim);

            saver = new Thread(delegate()
            {
                if (before != null) before.Join();
                var saved = new SavedClip { Length = done.Duration, Untitled = FileNames.Slug(title) == FileNames.Untitled };
                try
                {
                    saved.Gain = Finisher.Gain(done.Loudest, done.Bits, fullVolume);
                    saved.Path = FileNames.Next(folder, when, title);
                    Finisher.Finish(done.FilePath, saved.Path, done.Rate, done.Channels, done.Bits, saved.Gain);
                    saved.Quality = done.Quality;
                    saved.Note = done.Error;
                }
                catch (Exception ex)
                {
                    // The recording itself is safe. Naming it works even when the disk is full.
                    saved.Gain = 1;
                    saved.Path = done.FilePath;
                    saved.Quality = LoopbackRecorder.Describe(32, done.Rate, done.Channels);
                    saved.Note = done.Error != null ? done.Error + " Saved as it came in." : "Saved as it came in. " + ex.Message;
                    try
                    {
                        string named = FileNames.Next(folder, when, title);
                        File.Move(done.FilePath, named);
                        saved.Path = named;
                    }
                    catch (Exception) { }   // it keeps its temporary name
                }
                try { BeginInvoke(new MethodInvoker(delegate { ShowResult(saved); })); }
                catch (InvalidOperationException) { }   // the window has closed
            }) { Name = "Saver" };
            saver.Start();
        }

        sealed class SavedClip
        {
            public string Path, Quality, Note;
            public TimeSpan Length;
            public bool Untitled;
            public float Gain;
        }

        void ShowResult(SavedClip saved)
        {
            if (IsDisposed) return;
            saving--;
            int change = Finisher.Decibels(saved.Gain);
            lastIsUntitled = saved.Untitled;
            savedQuality = saved.Quality + (change == 0 ? "" : "  \u00B7  " + (change > 0 ? "+" : "") + change + " dB");
            ShowSaved(saved.Path, saved.Length);

            if (recorder != null || saving > 0)
            {
                if (saved.Note != null) heldNote = Join(heldNote, "An earlier clip: " + saved.Note);
                return;
            }
            string note = Join(heldNote, saved.Note);
            heldNote = null;
            ShowIdle(note);
            if (note == null) Say(change == 0 ? "Saved" : "Saved, volume " + (change > 0 ? "raised " : "lowered ") + Math.Abs(change) + " dB", Theme.Dim);
            if (!name.Focused) NameLastClip();   // a name typed while it was saving
            if (note != null) Say(note, Theme.Amber);
        }

        static string Join(string first, string second) { return first == null ? second : second == null ? first : first + " " + second; }

        // Typing a name after stopping names the clip just saved. Clips that
        // already have a name are left alone.
        void NameLastClip()
        {
            if (recorder != null || saving > 0 || savedPath == null || !lastIsUntitled || FileNames.Slug(name.Text) == FileNames.Untitled) return;
            try
            {
                string final = FileNames.Next(Path.GetDirectoryName(savedPath), DateTime.Now, name.Text);
                File.Move(savedPath, final);
                lastIsUntitled = false;
                ShowSaved(final, savedLength);
                Say("Renamed", Theme.Dim);
            }
            catch (Exception ex) { ShowIdle("Couldn't rename it: " + ex.Message); }
        }

        void Tick()
        {
            if (recorder == null) return;
            if (recorder.Ended)
            {
                StopRecording();
                return;
            }
            double peak = recorder.TakePeak();
            double level = peak > 0 ? Math.Max(0, Math.Min(1, (20 * Math.Log10(peak) + 54) / 54)) : 0;   // 54 dB, so quiet music still shows
            level = Math.Pow(level, 1.8);                                                                 // and loud music still moves
            Array.Copy(levels, 1, levels, 0, levels.Length - 1);
            levels[levels.Length - 1] = level;
            record.Level = level;

            if (recorder.PhoneQuality && !recorder.FromInput) Say("Phone quality (" + recorder.SourceQuality + "). End any call, then try again.", Theme.Amber);
            else if (recorder.Duration == TimeSpan.Zero) Say(recorder.FromInput ? "Waiting for the input" : "Waiting for sound", Theme.Dim);
            else if (recorder.PhoneQuality) Say("Phone quality (" + recorder.SourceQuality + ")", Theme.Amber);
            else Say(recorder.Quality + (recorder.Converted ? ", from " + LoopbackRecorder.Kilohertz(recorder.SourceRate) : ""), Theme.Dim);
            Invalidate(time);
            Invalidate(wave);
        }

        // ---- what the window says

        void Say(string text, Color color)
        {
            if (text == status && color == statusColor) return;
            status = text;
            statusColor = color;
            Invalidate(message);
        }

        // Back to waiting for a click, with a problem to report or none.
        void ShowIdle(string problem)
        {
            if (problem != null) Say(problem, Theme.Amber);
            else Say(hotKeyName == "" ? "" : hotKeyName + " works from any window", Theme.Dim);
            Invalidate();
        }

        void ShowSaved(string path, TimeSpan length)
        {
            savedPath = path;
            savedLength = length;
            if (!play.Visible)
            {
                play.Visible = show.Visible = true;
                Arrange();
            }
            Invalidate(clip);
        }

        void ShowFolder() { folderCard.Folder = settings.Folder; }

        // Works before, during and after a recording. A clip goes to whichever
        // folder is showing when it stops. Returns false if nothing was chosen.
        bool ChooseFolder()
        {
            if (choosing) return false;
            choosing = true;
            try
            {
                Activate();
                string start = settings.Folder != null && Directory.Exists(settings.Folder)
                    ? settings.Folder
                    : Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
                string folder = FolderPicker.Ask(this, "Choose where to save your recordings", start);
                if (folder == null) return false;

                string problem = WriteProblem(folder);
                if (problem != null)
                {
                    MessageBox.Show(this, "ZSnip can't save in that folder.\n\n" + problem, "ZSnip", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                settings.Folder = folder;
                settings.Save();
                ShowFolder();
                return true;
            }
            finally { choosing = false; }
        }

        // Finds out now, rather than after the music has played.
        static string WriteProblem(string folder)
        {
            string test = Path.Combine(folder, "zsnip-test-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (new FileStream(test, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.DeleteOnClose)) { }
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        void ShowInFolder()
        {
            if (savedPath == null) return;
            if (File.Exists(savedPath)) Process.Start("explorer.exe", "/select,\"" + savedPath + "\"");
            else ShowIdle("That file has been moved or deleted.");
        }

        void OpenSaved()
        {
            if (savedPath == null) return;
            try { Process.Start(savedPath); }
            catch (Exception ex) { ShowIdle("Couldn't play it: " + ex.Message); }
        }

        static string Clock(TimeSpan t)
        {
            return ((int)t.TotalMinutes).ToString(CultureInfo.InvariantCulture) + ":" + t.Seconds.ToString("00", CultureInfo.InvariantCulture);
        }
    }

    // ---------------------------------------------------------------- files

    static class Files
    {
        public static void TryDelete(string path)
        {
            try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    static class FileNames
    {
        public const string Untitled = "untitled";

        // 2026-12-27_tense-strings_clip_v01.wav, counting up when the name is used again.
        public static string Next(string folder, DateTime when, string name)
        {
            string stem = when.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "_" + Slug(name) + "_clip_v";
            for (int take = 1; ; take++)
            {
                string path = Path.Combine(folder, stem + take.ToString("00", CultureInfo.InvariantCulture) + ".wav");
                if (!File.Exists(path)) return path;
            }
        }

        public static string Slug(string name)
        {
            var slug = new StringBuilder();
            foreach (char c in (name ?? "").Trim().ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) slug.Append(c);
                else if (c != '\'' && c != '\u2019' && slug.Length > 0 && slug[slug.Length - 1] != '-') slug.Append('-');
                if (slug.Length >= 60) break;
            }
            string result = slug.ToString().Trim('-');
            return result == "" ? Untitled : result;
        }
    }

    sealed class Settings
    {
        public string Folder;   // null until one has been chosen
        public string Name = "";
        public bool Input;      // false records the output
        public bool HighRes;    // 24-bit, 96 kHz; false keeps what Windows is using
        public bool Full = true;

        internal static string Home = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        static string FilePath { get { return In("ZSnip"); } }

        static string In(string app) { return Path.Combine(Path.Combine(Home, app), "settings.txt"); }

        public static Settings Load()
        {
            var settings = new Settings();
            try
            {
                // The app was called TempTrack up to 1.2.0. Its settings are read until ZSnip has saved its own.
                string[] lines = File.ReadAllLines(File.Exists(FilePath) ? FilePath : In("TempTrack"));
                if (lines.Length > 1) settings.Name = lines[1];
                // Version 1.0 filled in a folder by itself, so only a folder saved by 1.1 or later counts as chosen.
                if (lines.Length > 2 && lines[0].Trim() != "") settings.Folder = lines[0].Trim();
                settings.Input = lines.Length > 3 && lines[3].Trim() == "input";
                settings.HighRes = lines.Length > 4 && lines[4].Trim() == "24-96";
                settings.Full = lines.Length <= 5 || lines[5].Trim() != "as-played";
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return settings;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, new[] { Folder ?? "", Name, "1.1", Input ? "input" : "output", HighRes ? "24-96" : "windows", Full ? "full" : "as-played" });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    // The folder window that Windows itself uses, with the address bar, drives and
    // recent places. If it can't be opened, the older folder list is used.
    static class FolderPicker
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHCreateItemFromParsingName(string path, IntPtr context, ref Guid id, out IShellItem item);

        const int Cancelled = unchecked((int)0x800704C7);
        const uint PickFolders = 0x20, RealFoldersOnly = 0x40, MustExist = 0x800, FileSystemPath = 0x80058000;

        public static string Ask(IWin32Window owner, string title, string start)
        {
            object made = null;
            try
            {
                made = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")));
                var dialog = (IFileDialog)made;
                uint options;
                Check(dialog.GetOptions(out options));
                Check(dialog.SetOptions(options | PickFolders | RealFoldersOnly | MustExist));
                Check(dialog.SetTitle(title));
                Check(dialog.SetOkButtonLabel("Save here"));

                IShellItem item;
                Guid itemId = typeof(IShellItem).GUID;
                if (SHCreateItemFromParsingName(start, IntPtr.Zero, ref itemId, out item) >= 0) dialog.SetFolder(item);

                int answer = dialog.Show(owner.Handle);
                if (answer == Cancelled) return null;
                Check(answer);
                Check(dialog.GetResult(out item));
                IntPtr text;
                Check(item.GetDisplayName(FileSystemPath, out text));
                try { return Marshal.PtrToStringUni(text); }
                finally { Marshal.FreeCoTaskMem(text); }
            }
            catch (Exception)
            {
                using (var old = new FolderBrowserDialog { Description = title, SelectedPath = start })
                    return old.ShowDialog(owner) == DialogResult.OK ? old.SelectedPath : null;
            }
            finally { if (made != null) Marshal.ReleaseComObject(made); }
        }

        static void Check(int result)
        {
            if (result < 0) Marshal.ThrowExceptionForHR(result);
        }
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem
    {
        [PreserveSig] int BindToHandler(IntPtr context, ref Guid handler, ref Guid id, out IntPtr result);
        [PreserveSig] int GetParent(out IShellItem parent);
        [PreserveSig] int GetDisplayName(uint form, out IntPtr name);
        [PreserveSig] int GetAttributes(uint mask, out uint attributes);
        [PreserveSig] int Compare(IShellItem other, uint hint, out int order);
    }

    // Every method has to be listed, in this order, even the unused ones.
    [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog
    {
        [PreserveSig] int Show(IntPtr owner);
        [PreserveSig] int SetFileTypes(uint count, IntPtr types);
        [PreserveSig] int SetFileTypeIndex(uint index);
        [PreserveSig] int GetFileTypeIndex(out uint index);
        [PreserveSig] int Advise(IntPtr events, out uint cookie);
        [PreserveSig] int Unadvise(uint cookie);
        [PreserveSig] int SetOptions(uint options);
        [PreserveSig] int GetOptions(out uint options);
        [PreserveSig] int SetDefaultFolder(IShellItem folder);
        [PreserveSig] int SetFolder(IShellItem folder);
        [PreserveSig] int GetFolder(out IShellItem folder);
        [PreserveSig] int GetCurrentSelection(out IShellItem item);
        [PreserveSig] int SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        [PreserveSig] int GetFileName(out IntPtr name);
        [PreserveSig] int SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        [PreserveSig] int SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        [PreserveSig] int SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        [PreserveSig] int GetResult(out IShellItem item);
    }

    // ---------------------------------------------------------------- sound

    // Writes 32-bit float or 24-bit WAV. Recording always uses 32-bit float, the format
    // Windows mixes sound in, so nothing is rounded or clipped on the way to the file.
    // The sizes in the header are refreshed as it goes, so a crash or power cut still
    // leaves a playable file.
    sealed class WavWriter : IDisposable
    {
        public const long MaxDataBytes = 4000000000L;   // a WAV file can't pass 4 GB
        public const int FloatStart = 58;               // where the sound begins in a 32-bit float file

        readonly FileStream file;
        readonly bool isFloat;
        readonly int byteRate, frameBytes, start;
        long nextHeader;
        bool complete;

        public long DataBytes { get; private set; }

        public WavWriter(string path, int rate, int channels, int bits)
        {
            isFloat = bits == 32;
            frameBytes = channels * bits / 8;
            byteRate = rate * frameBytes;
            nextHeader = byteRate;
            start = isFloat ? FloatStart : 44;
            file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 1 << 16);
            var w = new BinaryWriter(file);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write((uint)(start - 8)); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(isFloat ? 18u : 16u); w.Write((ushort)(isFloat ? 3 : 1)); w.Write((ushort)channels); w.Write((uint)rate);
            w.Write((uint)byteRate); w.Write((ushort)frameBytes); w.Write((ushort)bits);
            if (isFloat)
            {
                w.Write((ushort)0);
                w.Write(Encoding.ASCII.GetBytes("fact")); w.Write(4u); w.Write(0u);
            }
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(0u);
            w.Flush();
        }

        public void Write(byte[] data, int count)
        {
            file.Write(data, 0, count);
            DataBytes += count;
            if (DataBytes >= nextHeader)
            {
                nextHeader = DataBytes + byteRate;
                WriteSizes();
            }
        }

        void WriteSizes()
        {
            long end = file.Position;
            Put(4, start - 8 + DataBytes + DataBytes % 2);
            if (isFloat) Put(46, DataBytes / frameBytes);
            Put(start - 4, DataBytes);
            file.Position = end;
            file.Flush();
        }

        void Put(long position, long value)
        {
            file.Position = position;
            file.Write(BitConverter.GetBytes((uint)value), 0, 4);
        }

        // toDisk waits until Windows has really written it, not just promised to.
        public void Complete(bool toDisk)
        {
            if (complete) return;
            complete = true;
            if (DataBytes % 2 == 1) file.WriteByte(0);   // WAV files have an even length; 24-bit mono can come out odd
            WriteSizes();
            if (toDisk) file.Flush(true);
        }

        public void Dispose()
        {
            try { Complete(false); }
            finally { file.Dispose(); }
        }
    }

    // Turns a finished recording into the file that is kept. The volume can only be set
    // here, because the loudest moment isn't known until the recording has stopped.
    //
    // A recording is as quiet as the volume sliders it went through: the app's own, its
    // slider in the Windows mixer, and on some devices the main Windows volume too. The
    // mix is 32-bit float, so turning it back up afterward loses nothing.
    static class Finisher
    {
        const float Target = 0.891f;    // the loudest sample ends up at -1 dB, which leaves room for MP3 and AAC
        const float Most = 100;         // 40 dB, so a nearly silent clip isn't turned into loud hiss

        // One number for the whole clip, so loud and quiet parts keep their balance.
        public static float Gain(float loudest, int bits, bool full)
        {
            if (loudest > 1) return full ? Target / loudest : bits == 24 ? 1 / loudest : 1;   // over the maximum, so it would clip; only a 32-bit file can hold it
            if (!full || loudest <= 0) return 1;
            float gain = Math.Min(Target / loudest, Most);
            return gain < 1.06f ? 1 : gain;   // under half a dB can't be heard
        }

        public static int Decibels(float gain) { return (int)Math.Round(20 * Math.Log10(gain)); }

        // The finished file only gets its name once it is complete and on the disk, and only
        // then is the recording deleted. A power cut can't leave half a clip that looks whole.
        public static void Finish(string recording, string final, int rate, int channels, int bits, float gain)
        {
            if (bits == 32 && gain == 1)
            {
                File.Move(recording, final);
                return;
            }
            string part = recording + ".unfinished";
            try
            {
                using (var from = new FileStream(recording, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
                using (var to = new WavWriter(part, rate, channels, bits))
                {
                    from.Position = WavWriter.FloatStart;
                    Copy(from, to, bits, gain);
                    to.Complete(true);
                }
                File.Move(part, final);
            }
            catch (Exception)
            {
                Files.TryDelete(part);
                throw;
            }
            Files.TryDelete(recording);
        }

        static void Copy(Stream from, WavWriter to, int bits, float gain)
        {
            var raw = new byte[1 << 18];
            var samples = new float[raw.Length / 4];
            var result = new byte[raw.Length];
            for (;;)
            {
                int got = 0, more;
                while (got < raw.Length && (more = from.Read(raw, got, raw.Length - got)) > 0) got += more;
                int count = got / 4;
                if (count == 0) return;
                Buffer.BlockCopy(raw, 0, samples, 0, count * 4);
                for (int i = 0; i < count; i++) samples[i] *= gain;
                if (bits == 32) Buffer.BlockCopy(samples, 0, result, 0, count * 4);
                else
                    for (int i = 0; i < count; i++)
                    {
                        int x = (int)Math.Max(-8388608, Math.Min(8388607, Math.Round(samples[i] * 8388608.0)));
                        result[i * 3] = (byte)x;
                        result[i * 3 + 1] = (byte)(x >> 8);
                        result[i * 3 + 2] = (byte)(x >> 16);
                    }
                to.Write(result, count * bits / 8);
            }
        }
    }

    sealed class LoopbackRecorder
    {
        const float Silence = 0.0001f;        // -80 dB
        const int Loopback = 0x00020000;
        const int Resample = unchecked((int)0x88000000);   // Windows converts the rate, with its better converter
        const int HighRate = 96000;
        const double LeadInSeconds = 0.25;    // kept from before the first sound, so soft starts aren't clipped

        readonly ManualResetEvent started = new ManualResetEvent(false);
        readonly Queue<byte[]> leadIn = new Queue<byte[]>();
        readonly object peakLock = new object();
        Thread thread;
        volatile bool stopping;
        volatile bool ended;
        string startProblem;
        IMMDeviceEnumerator devices;
        string deviceId;
        int leadInBytes;
        bool highRes;
        int sourceRate, sourceChannels, bits, frameBytes;   // what Windows hands over
        int rate, channels;                                 // what goes into the file
        bool isFloat;
        float[] toLeft, toRight;   // how much of each surround channel goes to each side; null for mono and stereo
        bool heardSound;
        bool opened;
        float peak, loudest;
        long frames;

        public string FilePath { get; private set; }
        public bool FromInput { get; private set; }
        public string Error { get; private set; }
        public bool Ended { get { return ended; } }

        public TimeSpan Duration
        {
            get { return rate == 0 ? TimeSpan.Zero : TimeSpan.FromSeconds((double)Interlocked.Read(ref frames) / rate); }
        }

        // The finished file. Recording itself is always 32-bit float.
        public int Rate { get { return rate; } }
        public int Channels { get { return channels; } }
        public int Bits { get { return highRes ? 24 : 32; } }
        public string Quality { get { return Describe(Bits, rate, channels); } }

        // What Windows is mixing at.
        public int SourceRate { get { return sourceRate; } }
        public string SourceQuality { get { return Kilohertz(sourceRate) + (channels == 1 ? " mono" : " stereo"); } }
        public bool Converted { get { return rate != sourceRate; } }

        // Bluetooth headsets drop to phone quality while their microphone is in use.
        public bool PhoneQuality { get { return sourceRate < 32000; } }

        // Loudest sample of the whole recording. Read it after stopping.
        public float Loudest { get { return loudest; } }

        public static string Kilohertz(int rate) { return (rate / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + " kHz"; }

        // Such as "24-bit 96 kHz stereo".
        public static string Describe(int bits, int rate, int channels)
        {
            return bits + "-bit " + Kilohertz(rate) + (channels == 1 ? " mono" : " stereo");
        }

        // Loudest sample since the last call.
        public double TakePeak()
        {
            lock (peakLock) { float p = peak; peak = 0; return p; }
        }

        // Returns null when recording has begun, otherwise what went wrong.
        public string Start(string path, bool fromInput, bool highRes)
        {
            FilePath = path;
            FromInput = fromInput;
            this.highRes = highRes;
            heardSound = fromInput;   // only music playback waits for the first sound
            thread = new Thread(Run) { IsBackground = true, Name = "Recorder", Priority = ThreadPriority.AboveNormal };
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
            started.WaitOne();
            return startProblem;
        }

        public void Stop()
        {
            stopping = true;
            thread.Join();
        }

        void Run()
        {
            IAudioClient client = null;
            WavWriter wav = null;
            try
            {
                IAudioCaptureClient capture;
                try
                {
                    client = OpenDefaultDevice(out capture);
                    wav = new WavWriter(FilePath, rate, channels, 32);
                    Check(client.Start());
                }
                catch (Exception ex)
                {
                    startProblem = Explain(ex);
                    if (wav != null) { wav.Dispose(); wav = null; File.Delete(FilePath); }
                    return;
                }
                finally
                {
                    if (startProblem != null) ended = true;
                    started.Set();
                }

                int rounds = 0;
                while (!stopping)
                {
                    Drain(capture, wav);
                    if (wav.DataBytes >= WavWriter.MaxDataBytes)
                    {
                        Error = "Saved. It stopped by itself at the 4 GB limit for WAV files.";
                        break;
                    }
                    if (++rounds % 50 == 0 && DeviceSwitched())
                    {
                        Error = "Stopped and saved, because Windows switched to another " + (FromInput ? "input." : "output.");
                        break;
                    }
                    Thread.Sleep(10);
                }
                client.Stop();
                Drain(capture, wav);
            }
            catch (Exception ex)
            {
                // Usually the output device was unplugged or the disk is full. What was captured is kept.
                Error = "Recording stopped early. " + Explain(ex);
            }
            finally
            {
                try { if (wav != null) wav.Dispose(); }
                catch (Exception ex) { Error = Error ?? "The file may be incomplete. " + ex.Message; }   // the first problem is the one that matters
                if (client != null) Marshal.ReleaseComObject(client);
                ended = true;
            }
        }

        IAudioClient OpenDefaultDevice(out IAudioCaptureClient capture)
        {
            devices = (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
            IMMDevice device = DefaultDevice();
            Check(device.GetId(out deviceId));

            object found;
            Guid clientId = typeof(IAudioClient).GUID;
            Check(device.Activate(ref clientId, 23, IntPtr.Zero, out found));
            var client = (IAudioClient)found;

            IntPtr format;
            Check(client.GetMixFormat(out format));
            try
            {
                ReadFormat(format);
                int flags = FromInput ? 0 : Loopback;
                if (Converted)
                {
                    Marshal.WriteInt32(format, 4, rate);
                    Marshal.WriteInt32(format, 8, rate * frameBytes);
                    flags |= Resample;
                }
                Check(client.Initialize(0, flags, 10000000, 0, format, IntPtr.Zero));   // shared, 1 second of buffer
            }
            finally { Marshal.FreeCoTaskMem(format); }

            Guid captureId = typeof(IAudioCaptureClient).GUID;
            Check(client.GetService(ref captureId, out found));
            capture = (IAudioCaptureClient)found;
            opened = true;
            return client;
        }

        // The speakers, headphones or microphone Windows is using right now.
        IMMDevice DefaultDevice()
        {
            IMMDevice device;
            Check(devices.GetDefaultAudioEndpoint(FromInput ? 1 : 0, 0, out device));
            return device;
        }

        // After Windows switches to another device, the old one goes quiet
        // without any error, so this has to be checked for.
        bool DeviceSwitched()
        {
            string id;
            IMMDevice device = DefaultDevice();
            Check(device.GetId(out id));
            Marshal.ReleaseComObject(device);
            return id != deviceId;
        }

        void ReadFormat(IntPtr format)
        {
            int tag = (ushort)Marshal.ReadInt16(format, 0);
            sourceChannels = (ushort)Marshal.ReadInt16(format, 2);
            sourceRate = Marshal.ReadInt32(format, 4);
            rate = highRes ? HighRate : sourceRate;
            frameBytes = (ushort)Marshal.ReadInt16(format, 12);
            bits = (ushort)Marshal.ReadInt16(format, 14);
            if (tag == 0xFFFE) tag = Marshal.ReadInt32(format, 24);       // extensible: the real type is in SubFormat
            isFloat = tag == 3;
            if (!(isFloat && bits == 32) && !(tag == 1 && (bits == 16 || bits == 24 || bits == 32)))
                throw new NotSupportedException("Your sound device uses a format ZSnip can't read (type " + tag + ", " + bits + "-bit).");
            channels = Math.Min(sourceChannels, 2);
            if (sourceChannels > 2) PlanDownmix((ushort)Marshal.ReadInt16(format, 0) == 0xFFFE ? Marshal.ReadInt32(format, 20) : 0);
        }

        // Folds a surround output to stereo. Plain stereo music only uses the front
        // two speakers, so it comes through unchanged.
        void PlanDownmix(int speakers)
        {
            const float Minus3dB = 0.70710678f;
            const int Bass = 0x8, Left = 0x1 | 0x10 | 0x40 | 0x200 | 0x1000 | 0x8000, Right = 0x2 | 0x20 | 0x80 | 0x400 | 0x4000 | 0x20000;
            toLeft = new float[sourceChannels];
            toRight = new float[sourceChannels];
            int bit = 1;
            for (int c = 0; c < sourceChannels; c++)
            {
                while (bit != 0 && (speakers & bit) == 0) bit <<= 1;
                int speaker = bit != 0 ? bit : c == 0 ? 0x1 : c == 1 ? 0x2 : 0x8;   // unlabelled: use the first two only
                float level = speaker == 0x1 || speaker == 0x2 ? 1f : speaker == Bass ? 0f : Minus3dB;
                toLeft[c] = (speaker & Right) != 0 ? 0f : level;
                toRight[c] = (speaker & Left) != 0 ? 0f : level;
                bit <<= 1;
            }
        }

        void Drain(IAudioCaptureClient capture, WavWriter wav)
        {
            uint waiting;
            Check(capture.GetNextPacketSize(out waiting));
            while (waiting > 0)
            {
                IntPtr data;
                uint count, flags;
                ulong position, time;
                Check(capture.GetBuffer(out data, out count, out flags, out position, out time));
                float top;
                byte[] samples = Convert(data, (int)count, (flags & 2) != 0, out top);
                Check(capture.ReleaseBuffer(count));
                Keep(samples, top, wav);
                Check(capture.GetNextPacketSize(out waiting));
            }
        }

        byte[] Convert(IntPtr data, int count, bool silent, out float top)
        {
            var mixed = new float[count * channels];
            var result = new byte[mixed.Length * 4];
            top = 0;
            if (silent || count == 0) return result;

            var raw = new byte[count * frameBytes];
            Marshal.Copy(data, raw, 0, raw.Length);
            int sampleBytes = bits / 8;
            for (int f = 0; f < count; f++)
            {
                if (toLeft == null)
                {
                    for (int c = 0; c < channels; c++) mixed[f * channels + c] = Sample(raw, f * frameBytes + c * sampleBytes);
                    continue;
                }
                float left = 0, right = 0;
                for (int c = 0; c < sourceChannels; c++)
                {
                    float x = Sample(raw, f * frameBytes + c * sampleBytes);
                    left += x * toLeft[c];
                    right += x * toRight[c];
                }
                mixed[f * 2] = left;
                mixed[f * 2 + 1] = right;
            }
            foreach (float x in mixed) if (Math.Abs(x) > top) top = Math.Abs(x);
            Buffer.BlockCopy(mixed, 0, result, 0, result.Length);
            return result;
        }

        float Sample(byte[] raw, int i)
        {
            if (isFloat)
            {
                float x = BitConverter.ToSingle(raw, i);
                return float.IsNaN(x) || float.IsInfinity(x) ? 0 : x;
            }
            if (bits == 16) return BitConverter.ToInt16(raw, i) / 32768f;
            if (bits == 24) return (raw[i] | raw[i + 1] << 8 | (sbyte)raw[i + 2] << 16) / 8388608f;
            return BitConverter.ToInt32(raw, i) / 2147483648f;
        }

        // Skips the silence before the music starts.
        void Keep(byte[] samples, float top, WavWriter wav)
        {
            lock (peakLock) { if (top > peak) peak = top; }
            if (top > loudest) loudest = top;
            if (!heardSound)
            {
                leadIn.Enqueue(samples);
                leadInBytes += samples.Length;
                if (top < Silence)
                {
                    int limit = (int)(rate * LeadInSeconds) * channels * 4;
                    while (leadIn.Count > 1 && leadInBytes - leadIn.Peek().Length >= limit) leadInBytes -= leadIn.Dequeue().Length;
                    return;
                }
                heardSound = true;
                foreach (byte[] early in leadIn) Write(early, wav);
                leadIn.Clear();
                return;
            }
            Write(samples, wav);
        }

        void Write(byte[] samples, WavWriter wav)
        {
            wav.Write(samples, samples.Length);
            Interlocked.Add(ref frames, samples.Length / (channels * 4));
        }

        static void Check(int result)
        {
            if (result < 0) Marshal.ThrowExceptionForHR(result);
        }

        string Explain(Exception ex)
        {
            switch ((uint)Marshal.GetHRForException(ex))
            {
                case 0x80070490: return FromInput ? "Windows has no microphone or line in turned on." : "Windows has no sound output turned on.";
                case 0x80070005: return FromInput && !opened ? "Mic blocked. Allow it in Settings > Privacy > Microphone." : ex.Message;
                case 0x88890004: return "The sound device was unplugged or changed.";
                case 0x88890008: return highRes ? "This sound device can't record at 96 kHz. Turn off 24-bit / 96 kHz." : "ZSnip can't use this sound device's format.";
                case 0x8889000A: return "Another app has taken sole control of the sound device.";
                case 0x88890010: return "The Windows audio service isn't running.";
                default:
                    return string.IsNullOrEmpty(ex.Message)
                        ? "Windows sound error 0x" + Marshal.GetHRForException(ex).ToString("X8") + "."
                        : ex.Message;
            }
        }
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, int states, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid id, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result);
        [PreserveSig] int OpenPropertyStore(int access, out IntPtr properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, int flags, long bufferDuration, long period, IntPtr format, IntPtr session);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint frames);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long usual, out long minimum);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr handle);
        [PreserveSig] int GetService(ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong position, out ulong time);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }
}
