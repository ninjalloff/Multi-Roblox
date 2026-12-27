using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MultiRoblox
{
    // Reglages choisis dans l'appli. Ils ne servent qu'aux Roblox lances d'ici : on les ecrit juste avant le lancement,
    // puis un petit processus (--restore) remet ceux de l'utilisateur. Sans choix de sa part, seul le plein ecran est retire.
    public class RobloxSettings
    {
        public int Fps { get; set; }
        public int Quality { get; set; }          // 0 = automatique, sinon 1 a 10
        public bool LowTextures { get; set; }
        public double Sensitivity { get; set; }
        public double Volume { get; set; }        // 0 a 1

        public class Pending
        {
            public string At { get; set; }        // dernier lancement (ticks UTC)
            public Dictionary<string, string> Before { get; set; }
            public Dictionary<string, string> Applied { get; set; }
        }

        static readonly string SavedFile = Path.Combine(Program.DataDir, "reglages-lancement.json");
        static readonly string StateFile = Path.Combine(Program.DataDir, "reglages-temporaires.json");
        static readonly string[] Names = { "FramerateCap", "SavedQualityLevel", "GraphicsQualityLevel", "MouseSensitivity", "MouseSensitivityFirstPerson", "MouseSensitivityThirdPerson", "MasterVolume", "Fullscreen", "StartMaximized" };
        static readonly string Suffix = Program.Testing ? "_Test" : "";
        static readonly string ProcessName = Program.Testing ? "RobloxTest" : "RobloxPlayerBeta";

        static string RobloxDir
        {
            get { return Path.Combine(Program.Testing ? Program.DataDir : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox"); }
        }

        static string XmlPath
        {
            get
            {
                if (!Directory.Exists(RobloxDir)) return null;
                return Directory.GetFiles(RobloxDir, "GlobalBasicSettings_*.xml").Where(f => !f.EndsWith("_Studio.xml")).OrderByDescending(f => File.GetLastWriteTimeUtc(f)).FirstOrDefault();
            }
        }

        // ---- Choix de l'utilisateur

        // null = aucun reglage choisi : on ne touche pas a ceux de Roblox.
        public static RobloxSettings Load()
        {
            try { return File.Exists(SavedFile) ? new JavaScriptSerializer().Deserialize<RobloxSettings>(File.ReadAllText(SavedFile)) : null; }
            catch (Exception) { return null; }
        }

        public void Save() { File.WriteAllText(SavedFile, new JavaScriptSerializer().Serialize(this)); }

        public static void Forget() { File.Delete(SavedFile); }

        public void Eco() { Fps = 30; Quality = 1; LowTextures = true; }

        // Les reglages habituels de Roblox, pour remplir la fenetre.
        public static RobloxSettings Current()
        {
            string path = XmlPath;
            var v = path == null ? new Dictionary<string, string>() : Normal(File.ReadAllText(path), ReadState());
            return new RobloxSettings
            {
                Fps = (int)Number(v, "FramerateCap", 60),
                Quality = Math.Max(0, Math.Min(10, (int)Number(v, "SavedQualityLevel", 0))),
                Sensitivity = Number(v, "MouseSensitivity", 0.5),
                Volume = Number(v, "MasterVolume", 1)
            };
        }

        static double Number(Dictionary<string, string> v, string name, double fallback)
        {
            string s;
            double d;
            return v.TryGetValue(name, out s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : fallback;
        }

        // ---- Fichier de reglages de Roblox

        static Group Find(string xml, string name)
        {
            return Regex.Match(xml, "<(bool|int|token|float|Vector2) name=\"" + name + "\">(.*?)</\\1>", RegexOptions.Singleline).Groups[2];
        }

        static string Set(string xml, string name, string value)
        {
            Group g = Find(xml, name);
            return g.Success ? xml.Remove(g.Index, g.Length).Insert(g.Index, value) : xml;
        }

        static double[] Numbers(string s)
        {
            return Regex.Matches(s, @"-?\d+(\.\d+)?(e-?\d+)?").Cast<Match>().Select(m => double.Parse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray();
        }

        // Roblox reecrit 0.2 en 0.200000003.
        static bool Same(string a, string b)
        {
            if (a.Trim() == b.Trim()) return true;
            double[] x = Numbers(a), y = Numbers(b);
            return x.Length > 0 && x.Length == y.Length && x.Zip(y, (i, j) => Math.Abs(i - j) < 0.001).All(ok => ok);
        }

        // Les valeurs de l'utilisateur : celles du fichier, sauf celles que l'appli y a mises.
        // Une valeur changee en jeu differe de la notre : elle est gardee.
        static Dictionary<string, string> Normal(string xml, Pending state)
        {
            var v = new Dictionary<string, string>();
            foreach (string name in Names)
            {
                Group g = Find(xml, name);
                if (!g.Success) continue;
                // Roblox recalcule GraphicsQualityLevel d'apres SavedQualityLevel : les deux vont ensemble.
                string key = name == "GraphicsQualityLevel" ? "SavedQualityLevel" : name;
                bool ours = state != null && state.Before.ContainsKey(name) && state.Applied.ContainsKey(key) && Same(Find(xml, key).Value, state.Applied[key]);
                v[name] = ours ? state.Before[name] : g.Value;
            }
            return v;
        }

        static Dictionary<string, string> Wanted(RobloxSettings s, string xml)
        {
            var v = new Dictionary<string, string> { { "Fullscreen", "false" }, { "StartMaximized", "false" } };
            if (s == null) return v;
            string sens = s.Sensitivity.ToString("0.###", CultureInfo.InvariantCulture);
            v["FramerateCap"] = s.Fps.ToString();
            v["SavedQualityLevel"] = s.Quality.ToString();
            v["GraphicsQualityLevel"] = (s.Quality <= 1 ? s.Quality : s.Quality * 2 + 1).ToString();
            v["MasterVolume"] = s.Volume.ToString("0.##", CultureInfo.InvariantCulture);
            v["MouseSensitivity"] = sens;
            foreach (string name in new[] { "MouseSensitivityFirstPerson", "MouseSensitivityThirdPerson" })
                v[name] = Regex.Replace(Find(xml, name).Value, "<([XY])>[^<]*<", m => "<" + m.Groups[1].Value + ">" + sens + "<");
            return v;
        }

        static void WriteXml(string path, string old, Dictionary<string, string> values)
        {
            string xml = values.Aggregate(old, (x, kv) => Set(x, kv.Key, kv.Value));
            if (xml != old) File.WriteAllText(path, xml, new UTF8Encoding(false));
        }

        // ---- Options de lancement

        // Uniquement des options de la liste autorisee par Roblox (devforum.roblox.com/t/3966569).
        static void WriteFlags(bool lowTextures, bool lowQuality)
        {
            string versions = Path.Combine(RobloxDir, "Versions");
            if (!Directory.Exists(versions)) return;
            foreach (string dir in Directory.GetDirectories(versions).Where(d => File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe"))))
            {
                string file = Path.Combine(dir, "ClientSettings", "ClientAppSettings.json");
                var json = new JavaScriptSerializer();
                var flags = (File.Exists(file) ? json.Deserialize<Dictionary<string, object>>(File.ReadAllText(file)) : null) ?? new Dictionary<string, object>();
                bool changed = Flag(flags, "DFFlagTextureQualityOverrideEnabled", "True", lowTextures);
                changed |= Flag(flags, "DFIntTextureQualityOverride", "0", lowTextures);
                changed |= Flag(flags, "DFIntDebugFRMQualityLevelOverride", "1", lowQuality);
                if (!changed) continue;
                if (flags.Count == 0) { File.Delete(file); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, json.Serialize(flags), new UTF8Encoding(false));
            }
        }

        static bool Flag(Dictionary<string, object> flags, string name, string value, bool on)
        {
            object old;
            bool ours = flags.TryGetValue(name, out old) && string.Equals(Convert.ToString(old), value, StringComparison.OrdinalIgnoreCase);
            if (on == ours) return false;
            if (on) flags[name] = value; else flags.Remove(name);
            return true;
        }

        // ---- Avant et apres un lancement

        static Pending ReadState()
        {
            try { return File.Exists(StateFile) ? new JavaScriptSerializer().Deserialize<Pending>(File.ReadAllText(StateFile)) : null; }
            catch (Exception) { return new Pending { At = "0", Before = new Dictionary<string, string>(), Applied = new Dictionary<string, string>() }; }
        }

        static void WriteState(Pending p) { File.WriteAllText(StateFile, new JavaScriptSerializer().Serialize(p)); }

        // L'appli et le processus --restore ecrivent les memes fichiers.
        static void Locked(Action work)
        {
            using (var m = new Mutex(false, @"Local\MultiRoblox_Settings" + Suffix))
            {
                try { if (!m.WaitOne(5000)) throw new TimeoutException(); }
                catch (AbandonedMutexException) { }
                try { work(); }
                finally { m.ReleaseMutex(); }
            }
        }

        public static void ApplyForLaunch()
        {
            Locked(() =>
            {
                RobloxSettings s = Load();
                string path = XmlPath, xml = path == null ? "" : File.ReadAllText(path);
                var before = Normal(xml, ReadState());
                var wanted = Wanted(s, xml);
                // L'etat d'abord : meme si l'appli s'arrete ici, tout pourra etre remis.
                WriteState(new Pending { At = DateTime.UtcNow.Ticks.ToString(), Before = before, Applied = wanted });
                if (path != null)
                {
                    foreach (var kv in wanted) before[kv.Key] = kv.Value;
                    WriteXml(path, xml, before);
                }
                WriteFlags(s != null && s.LowTextures, s != null && s.Quality == 1);
            });
            StartRestore();
        }

        static void StartRestore()
        {
            Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--restore") { UseShellExecute = false }).Dispose();
        }

        // A l'ouverture de l'appli : termine une remise en place interrompue, et nettoie ce que les versions
        // jusqu'a la 1.8 laissaient dans Roblox (mode eco active d'office, meme pour un Roblox ouvert normalement).
        public static void CleanUp()
        {
            string saved = Path.Combine(Program.DataDir, "reglages.json"), origin = Path.Combine(Program.DataDir, "reglages-origine.json"), off = Path.Combine(Program.DataDir, "mode-leger-off");
            if (File.Exists(saved) || File.Exists(origin) || File.Exists(off))
                Locked(() =>
                {
                    var json = new JavaScriptSerializer();
                    Dictionary<string, string> before = null;
                    RobloxSettings s = null;
                    try { if (File.Exists(origin)) before = json.Deserialize<Dictionary<string, string>>(File.ReadAllText(origin)); } catch (Exception) { }
                    try { if (File.Exists(saved)) s = json.Deserialize<RobloxSettings>(File.ReadAllText(saved)); } catch (Exception) { }
                    before = before ?? new Dictionary<string, string>();
                    if (s == null)
                    {
                        s = new RobloxSettings { Sensitivity = Number(before, "MouseSensitivity", 0.5), Volume = Number(before, "MasterVolume", 1), Fps = (int)Number(before, "FramerateCap", 60), Quality = (int)Number(before, "SavedQualityLevel", 0) };
                        if (!File.Exists(off)) s.Eco();
                    }
                    if (!File.Exists(StateFile)) WriteState(new Pending { At = "0", Before = before, Applied = Wanted(s, "") });
                    foreach (string f in new[] { saved, origin, off }) File.Delete(f);
                });
            if (File.Exists(StateFile)) StartRestore();
        }

        // Processus --restore : il s'arrete quand tout est remis et que les Roblox sont fermes.
        public static int RunRestore()
        {
            using (var single = new Mutex(false, @"Local\MultiRoblox_Restore" + Suffix))
            {
                // Un autre tourne deja : il verra le nouveau lancement. S'il etait en train de s'arreter, on prend sa place.
                try { if (!single.WaitOne(5000)) return 0; }
                catch (AbandonedMutexException) { }
                int closed = 0;
                string started = null; // dernier lancement dont le Roblox a fini de demarrer, meme s'il est ferme depuis
                bool done = false;
                while (!done)
                {
                    try
                    {
                        Locked(() =>
                        {
                            Pending state = ReadState();
                            if (state == null) { done = true; return; }
                            bool open;
                            if (Started(state, out open)) started = state.At;
                            if (started != state.At) { closed = 0; return; }
                            string path = XmlPath;
                            if (path != null)
                            {
                                string xml = File.ReadAllText(path);
                                WriteXml(path, xml, Normal(xml, state));
                            }
                            WriteFlags(false, false);
                            // Roblox reecrit son fichier en se fermant : on attend un peu avant le dernier passage.
                            closed = open ? 0 : closed + 1;
                            if (closed < 5) return;
                            File.Delete(StateFile);
                            done = true;
                        });
                    }
                    catch (IOException) { /* fichier occupe : on reessaie */ }
                    catch (UnauthorizedAccessException) { }
                    catch (TimeoutException) { }
                    if (!done) Thread.Sleep(1000);
                }
                single.ReleaseMutex();
            }
            return 0;
        }

        // Roblox lit ses reglages en demarrant : on les laisse jusqu'a ce que sa fenetre soit la depuis un moment.
        static bool Started(Pending state, out bool open)
        {
            long at;
            long.TryParse(state.At, out at);
            var launched = new DateTime(at, DateTimeKind.Utc);
            bool ready = false;
            Process[] all = Process.GetProcessesByName(ProcessName);
            open = all.Length > 0;
            foreach (Process p in all)
                using (p)
                {
                    try
                    {
                        DateTime start = p.StartTime.ToUniversalTime();
                        if (start >= launched && (DateTime.UtcNow - start).TotalSeconds > 15 && p.MainWindowHandle != IntPtr.Zero) ready = true;
                    }
                    catch (Exception) { /* ferme entre-temps, ou acces refuse : le delai ci-dessous suffit */ }
                }
            return ready || (DateTime.UtcNow - launched).TotalSeconds >= 120;
        }
    }

    // Curseur a crans : souris, molette et fleches du clavier.
    class RoundSlider : Control
    {
        readonly int max;
        int value;
        public event Action ValueChanged;
        public int Value
        {
            get { return value; }
            set
            {
                int v = Math.Max(0, Math.Min(max, value));
                if (v == this.value) return;
                this.value = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged();
            }
        }

        public RoundSlider(int max)
        {
            this.max = max;
            Height = Ui.S(28);
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
        }

        void FromMouse(int x)
        {
            float pad = Height / 2f;
            Value = (int)Math.Round((x - pad) / (Width - 2 * pad) * max);
        }

        protected override void OnMouseDown(MouseEventArgs e) { Focus(); FromMouse(e.X); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (e.Button == MouseButtons.Left) FromMouse(e.X); base.OnMouseMove(e); }
        protected override void OnMouseWheel(MouseEventArgs e) { Value += Math.Sign(e.Delta); base.OnMouseWheel(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) Value--;
            if (e.KeyCode == Keys.Right) Value++;
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Ui.Behind(this));
            float pad = Height / 2f, x = pad + (Width - 2 * pad) * value / max, bar = Ui.S(6);
            Ui.Fill(g, new RectangleF(pad, (Height - bar) / 2, Width - 2 * pad, bar), bar / 2, Ui.Btn);
            if (x > pad) Ui.Fill(g, new RectangleF(pad, (Height - bar) / 2, x - pad, bar), bar / 2, Ui.Accent);
            float r = Ui.S(Focused ? 10 : 8);
            using (var b = new SolidBrush(Ui.Text)) g.FillEllipse(b, x - r, Height / 2f - r, 2 * r, 2 * r);
        }
    }

    class SettingsForm : Form
    {
        static readonly int[] FpsSteps = { 30, 60, 120, 144, 165, 240 };
        const double SensStep = 0.05;
        readonly RoundSlider fps, quality, sens, volume;
        readonly RoundCheck textures;
        int y;

        public SettingsForm(RobloxSettings current)
        {
            Text = Lang.T("Réglages Roblox");
            BackColor = Ui.Back;
            ForeColor = Ui.Text;
            Font = Ui.F(9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Ui.DarkTitle(this);
            int width = Ui.S(460);
            y = Ui.S(16);

            fps = AddSlider(width, Lang.T("FPS max"), FpsSteps.Length - 1, i => FpsSteps[i].ToString());
            quality = AddSlider(width, Lang.T("Qualité graphique"), 10, i => i == 0 ? "Auto" : i + " / 10");
            sens = AddSlider(width, Lang.T("Sensibilité souris"), Math.Max(80, SensIndex(current.Sensitivity) + 1) - 1, i => ((i + 1) * SensStep).ToString("0.00"));
            volume = AddSlider(width, Lang.T("Volume"), 20, i => i * 5 + " %");

            textures = new RoundCheck { Left = Ui.S(20), Top = y, AccessibleName = Lang.T("Textures au minimum (moins de RAM)") };
            var text = new Label { Text = Lang.T("Textures au minimum (moins de RAM)"), Left = Ui.S(52), Top = y + Ui.S(3), AutoSize = true, Cursor = Cursors.Hand };
            text.Click += (s, e) => textures.Checked = !textures.Checked;
            y += Ui.S(38);

            var eco = new RoundButton(Lang.T("Mode éco"), 120, Ui.Btn) { Left = Ui.S(20), Top = y };
            var normal = new RoundButton(Lang.T("Mes réglages habituels"), 190, Ui.Btn) { DialogResult = DialogResult.Ignore, Left = eco.Right + Ui.S(8), Top = y };
            y += Ui.S(50);
            var note = new Label
            {
                Text = Lang.T("Seulement pour les Roblox lancés depuis l'appli, sur tous les comptes. Le Roblox que tu ouvres normalement garde tes réglages habituels."),
                Left = Ui.S(20), Top = y, MaximumSize = new Size(width - Ui.S(40), 0), AutoSize = true, ForeColor = Ui.Dim, Font = Ui.F(9)
            };
            y += note.PreferredHeight + Ui.S(16);
            var ok = new RoundButton(Lang.T("Enregistrer"), 130, Ui.Accent) { Top = y, DialogResult = DialogResult.OK };
            ok.Left = width - ok.Width - Ui.S(20);
            var cancel = new RoundButton(Lang.T("Annuler"), 100, Ui.Btn) { Top = y, DialogResult = DialogResult.Cancel };
            cancel.Left = ok.Left - cancel.Width - Ui.S(8);
            Controls.AddRange(new Control[] { textures, text, eco, normal, note, cancel, ok });
            AcceptButton = ok;
            CancelButton = cancel;
            ClientSize = new Size(width, y + Ui.S(52));

            eco.Click += (s, e) => { RobloxSettings v = Result; v.Eco(); ShowValues(v); };
            ShowValues(current);
        }

        RoundSlider AddSlider(int width, string name, int max, Func<int, string> format)
        {
            var label = new Label { Text = name, Left = Ui.S(20), Top = y, AutoSize = true, Font = Ui.F(9.5f, FontStyle.Bold) };
            var value = new Label { Text = format(0), Left = width - Ui.S(140), Top = y, Width = Ui.S(120), Height = Ui.S(20), TextAlign = ContentAlignment.TopRight, ForeColor = Ui.Dim };
            var slider = new RoundSlider(max) { Left = Ui.S(12), Top = y + Ui.S(22), Width = width - Ui.S(24), AccessibleName = name };
            slider.ValueChanged += () => value.Text = format(slider.Value);
            Controls.AddRange(new Control[] { label, value, slider });
            y += Ui.S(62);
            return slider;
        }

        static int SensIndex(double v) { return Math.Max(0, (int)Math.Round(v / SensStep) - 1); }

        void ShowValues(RobloxSettings s)
        {
            // Cran le plus proche si Roblox avait une valeur hors liste.
            fps.Value = Array.IndexOf(FpsSteps, FpsSteps.OrderBy(f => Math.Abs(f - s.Fps)).First());
            quality.Value = s.Quality;
            sens.Value = SensIndex(s.Sensitivity);
            volume.Value = (int)Math.Round(s.Volume * 20);
            textures.Checked = s.LowTextures;
        }

        public RobloxSettings Result
        {
            get
            {
                return new RobloxSettings
                {
                    Fps = FpsSteps[fps.Value], Quality = quality.Value, LowTextures = textures.Checked,
                    Sensitivity = Math.Round((sens.Value + 1) * SensStep, 2), Volume = volume.Value / 20.0
                };
            }
        }
    }
}
