// Opens the real window and checks it at every display size: nothing may overlap,
// leave the window or be cut off. Also checks keys, mouse buttons and minimizing.
//
//   WindowTest.exe              run the checks
//   WindowTest.exe <folder>     run the checks and save pictures there

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ZSnip
{
    static class WindowTest
    {
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, IntPtr l);

        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        static readonly float[] Scales = { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.25f, 2.5f };
        static int failures;

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string pictures = args.Length > 0 ? args[0] : null;
            // Settings go to an empty folder, so the test never touches the real ones.
            Settings.Home = Path.Combine(Path.GetTempPath(), "zsnip-settings-" + Guid.NewGuid().ToString("N"));
            OldSettings();

            Sizes(pictures);
            if (pictures != null) ReadmePicture(Path.Combine(pictures, "zsnip.png"));
            Minimized();
            KeysAndMouse();
            Recorder();

            Directory.Delete(Settings.Home, true);
            Console.WriteLine(failures == 0 ? "All checks passed." : failures + " checks failed.");
            return failures == 0 ? 0 : 1;
        }

        // Settings saved while the app was called TempTrack carry over.
        static void OldSettings()
        {
            Directory.CreateDirectory(Path.Combine(Settings.Home, "TempTrack"));
            File.WriteAllLines(Path.Combine(Settings.Home, "TempTrack", "settings.txt"), new[] { @"D:\Film", "chase", "1.1", "input" });
            Settings old = Settings.Load();
            Check(old.Folder == @"D:\Film" && old.Name == "chase" && old.Input, "Settings from TempTrack were not read");

            old.Folder = @"D:\New";
            old.Save();
            Check(Settings.Load().Folder == @"D:\New", "ZSnip's own settings were not used first");

            Directory.Delete(Settings.Home, true);
            Check(Settings.Load().Folder == null, "A new install should have no folder chosen");
            Directory.CreateDirectory(Settings.Home);
        }

        static void Sizes(string pictures)
        {
            using (MainForm form = Open())
            {
                foreach (bool clip in new[] { false, true })
                {
                    if (clip) ShowClip(form, @"C:\clips\2026-12-27_river-chase_clip_v01.wav");
                    foreach (float scale in Scales)
                    {
                        SetScale(form, scale);
                        Layout(form);
                        if (pictures != null) Picture(form, Path.Combine(pictures, (clip ? "clip-" : "start-") + (int)(Scale(form) * 100) + ".png"));
                    }
                }

                // Moving to a monitor with a different scale.
                IntPtr bounds = Marshal.AllocHGlobal(16);
                Marshal.Copy(new[] { 50, 60, 700, 900 }, 0, bounds, 4);
                foreach (int dpi in new[] { 96, 144, 192 })
                {
                    SendMessage(form.Handle, 0x02E0, new IntPtr(dpi | dpi << 16), bounds);
                    Application.DoEvents();
                    Layout(form);
                }
                Marshal.FreeHGlobal(bounds);
            }
        }

        static void Layout(MainForm form)
        {
            float scale = Scale(form);
            int before = failures;
            List<Control> controls = form.Controls.Cast<Control>().Where(c => c.Visible).ToList();
            var window = new Rectangle(Point.Empty, form.ClientSize);
            foreach (Control a in controls)
            {
                Check(window.Contains(a.Bounds), a.GetType().Name + " is outside the window");
                foreach (Control b in controls) if (a != b) Check(!a.Bounds.IntersectsWith(b.Bounds), a.GetType().Name + " overlaps " + b.GetType().Name);
            }

            var card = Field<Rectangle>(form, "stage");
            string[] areas = { "time", "wave", "action", "message" };
            foreach (string a in areas)
            {
                var area = Field<Rectangle>(form, a);
                Check(card.Contains(area), a + " is outside its card");
                foreach (Control c in controls) Check(!c.Bounds.IntersectsWith(area), a + " is under " + c.GetType().Name);
                foreach (string b in areas) if (a != b) Check(!area.IntersectsWith(Field<Rectangle>(form, b)), a + " overlaps " + b);
            }

            Fits(scale, "Change", "Segoe UI Semibold", 13, 68);
            Fits(scale, "Choose", "Segoe UI Semibold", 13, 68);
            Fits(scale, "No folder chosen", "Segoe UI Semibold", 14, 204);
            Fits(scale, "Output", "Segoe UI Semibold", 14, 78);
            Fits(scale, "Name", "Segoe UI", 13, 48);
            Fits(scale, "1:23:45", "Segoe UI Semilight", 46, 348);
            Fits(scale, "Ctrl+Shift+F9 works from any window", "Segoe UI", 13, 356);

            var message = Field<Rectangle>(form, "message");
            foreach (string text in new[]
            {
                "Phone quality (16 kHz mono). End any call, then try again.",
                "Stopped and saved, because Windows switched to another output.",
                "Mic blocked. Allow it in Settings > Privacy > Microphone.",
                "Another app has taken sole control of the sound device."
            })
            {
                Size size = TextRenderer.MeasureText(text, Theme.Font("Segoe UI", (int)Math.Round(13 * scale)), new Size(message.Width, 9999), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                Check(size.Height <= message.Height + 2, "message is too tall: " + text);
            }
            Console.WriteLine((scale * 100).ToString("0") + "%  " + form.ClientSize.Width + " x " + form.ClientSize.Height + "  " + (failures == before ? "ok" : "FAILED"));
        }

        static void Fits(float scale, string text, string family, float size, float room)
        {
            int width = TextRenderer.MeasureText(text, Theme.Font(family, (int)Math.Round(size * scale)), Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
            Check(width <= room * scale, "\"" + text + "\" is cut off: " + width + " of " + (int)(room * scale));
        }

        // The first clip makes the window taller. If it's minimized then, it has to come back right.
        static void Minimized()
        {
            using (MainForm form = Open())
            {
                Size start = form.ClientSize;
                form.WindowState = FormWindowState.Minimized;
                Application.DoEvents();
                ShowClip(form, @"C:\clips\a.wav");
                form.WindowState = FormWindowState.Normal;
                for (int i = 0; i < 20; i++) { Application.DoEvents(); Thread.Sleep(20); }
                Check(form.ClientSize.Width == start.Width && form.ClientSize.Height > start.Height && form.ClientSize.Height < start.Height * 1.3, "wrong size after minimizing: " + form.ClientSize);
            }
        }

        static void KeysAndMouse()
        {
            const int KeyDown = 0x100, LeftDown = 0x201, LeftUp = 0x202, RightDown = 0x204, RightUp = 0x205;
            using (MainForm form = Open())
            {
                ShowClip(form, @"C:\clips\a.wav");
                typeof(MainForm).GetField("savedPath", Any).SetValue(form, null);   // so a click opens nothing
                IconButton button = form.Controls.OfType<IconButton>().First();
                int clicks = 0;
                button.Click += delegate { clicks++; };
                int middle = 20 | 20 << 16;

                Send(button, KeyDown, (int)Keys.Space, 1);
                for (int i = 0; i < 5; i++) Send(button, KeyDown, (int)Keys.Space, 0x40000001);
                Check(clicks == 1, "a held key should count once, not " + clicks);
                Send(button, LeftDown, 1, middle);
                Send(button, LeftUp, 0, middle);
                Check(clicks == 2, "a left click should count");
                Send(button, RightDown, 2, middle);
                Send(button, RightUp, 0, middle);
                Check(clicks == 2, "a right click should do nothing");

                SourceSwitch source = form.Controls.OfType<SourceSwitch>().First();
                bool input = source.Input;
                int other = (input ? 10 : source.Width - 10) | 20 << 16;
                Send(source, RightDown, 2, other);
                Check(source.Input == input, "a right click should not switch the source");
                Send(source, LeftDown, 1, other);
                Check(source.Input != input, "a left click should switch the source");
                source.Input = input;   // put the setting back
            }
        }

        // Works with or without a sound device: it either records or says why it can't.
        static void Recorder()
        {
            foreach (bool input in new[] { false, true })
            {
                string path = Path.Combine(Path.GetTempPath(), "zsnip-" + Guid.NewGuid().ToString("N") + ".wav");
                var recorder = new LoopbackRecorder();
                string problem = recorder.Start(path, input);
                if (problem == null)
                {
                    Thread.Sleep(300);
                    recorder.Stop();
                    Check(new FileInfo(path).Length >= 58, "the file has no header");
                    File.Delete(path);
                }
                else Check(problem.Length > 0 && !File.Exists(path), "a failed start should leave no file");
                Console.WriteLine((input ? "Input:  " : "Output: ") + (problem ?? "recorded at " + recorder.Quality));
            }
        }

        // The window while recording, with made-up music.
        static void ReadmePicture(string path)
        {
            using (MainForm form = Open())
            {
                SetScale(form, 1.5f);
                form.Controls.OfType<FolderCard>().First().Folder = @"D:\Film\Temp Tracks";
                form.Controls.OfType<TextBox>().First().Text = "river chase";

                var recorder = new LoopbackRecorder();
                Set(recorder, "rate", 48000);
                Set(recorder, "channels", 2);
                Set(recorder, "frames", 48000L * 42);
                Set(form, "recorder", recorder);
                Set(form, "status", recorder.Quality);
                double[] levels = Field<double[]>(form, "levels");
                for (int i = 0; i < levels.Length; i++) levels[i] = 0.18 + 0.75 * Math.Abs(Math.Sin(i * 0.11 + 0.4)) * (0.55 + 0.45 * Math.Abs(Math.Sin(i * 0.83)));
                RecordButton button = form.Controls.OfType<RecordButton>().First();
                button.Recording = true;
                button.Level = 0.8;
                form.Controls.OfType<SourceSwitch>().First().Enabled = false;

                Picture(form, path);
                Set(form, "recorder", null);
                form.Controls.OfType<TextBox>().First().Text = "";
            }
        }

        // ---- helpers

        static MainForm Open()
        {
            var form = new MainForm();
            form.Show();
            Application.DoEvents();
            return form;
        }

        static void SetScale(MainForm form, float scale)
        {
            typeof(MainForm).GetField("zoom", Any).SetValue(form, scale);
            typeof(MainForm).GetMethod("Arrange", Any).Invoke(form, null);
            Application.DoEvents();
        }

        static void ShowClip(MainForm form, string path)
        {
            typeof(MainForm).GetField("savedQuality", Any).SetValue(form, "48 kHz stereo");
            typeof(MainForm).GetMethod("ShowSaved", Any).Invoke(form, new object[] { path, TimeSpan.FromSeconds(83) });
            Application.DoEvents();
        }

        static float Scale(MainForm form) { return Field<float>(form, "zoom"); }
        static T Field<T>(MainForm form, string name) { return (T)typeof(MainForm).GetField(name, Any).GetValue(form); }

        static void Set(object target, string name, object value) { target.GetType().GetField(name, Any).SetValue(target, value); }

        static void Send(Control to, int message, int w, int l)
        {
            SendMessage(to.Handle, message, new IntPtr(w), new IntPtr(l));
            Application.DoEvents();
        }

        static void Picture(MainForm form, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            form.TopMost = true;
            form.Refresh();
            Application.DoEvents();
            Thread.Sleep(150);
            using (var picture = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
            {
                using (Graphics g = Graphics.FromImage(picture)) g.CopyFromScreen(form.PointToScreen(Point.Empty), Point.Empty, picture.Size);
                picture.Save(path);
            }
        }

        static void Check(bool ok, string what)
        {
            if (ok) return;
            failures++;
            Console.WriteLine("  " + what);
        }
    }
}
