using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MultiRoblox
{
    // Reglages choisis dans l'appli, ecrits dans les fichiers de Roblox avant chaque lancement.
    public class RobloxSettings
    {
        public int Fps { get; set; }
        public int Quality { get; set; }          // 0 = automatique, sinon 1 a 10
        public bool LowTextures { get; set; }
        public double Sensitivity { get; set; }
        public double Volume { get; set; }        // 0 a 1

        static readonly string SavedFile = Path.Combine(Program.DataDir, "reglages.json");
        static readonly string BackupFile = Path.Combine(Program.DataDir, "reglages-origine.json");
        static readonly string EcoOffFile = Path.Combine(Program.DataDir, "mode-leger-off"); // choix fait dans une version precedente
        static readonly string[] Names = { "FramerateCap", "SavedQualityLevel", "GraphicsQualityLevel", "MouseSensitivity", "MasterVolume" };

        public static string RobloxDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox"); }
        }

        static string XmlPath(string roblox) { return Path.Combine(roblox, "GlobalBasicSettings_13.xml"); }

        public static RobloxSettings Load(string roblox)
        {
            if (File.Exists(SavedFile))
            {
                try { return new JavaScriptSerializer().Deserialize<RobloxSettings>(File.ReadAllText(SavedFile)); }
                catch (Exception) { /* fichier abime : on repart des reglages de Roblox */ }
            }
            RobloxSettings s = Original(roblox);
            if (!File.Exists(EcoOffFile)) s.Eco();
            return s;
        }

        public void Save() { File.WriteAllText(SavedFile, new JavaScriptSerializer().Serialize(this)); }

        public void Eco() { Fps = 30; Quality = 1; LowTextures = true; }

        // Les reglages d'avant l'appli.
        public static RobloxSettings Original(string roblox)
        {
            Dictionary<string, string> v = Backup(roblox);
            return new RobloxSettings
            {
                Fps = (int)Number(v, "FramerateCap", 60),
                Quality = (int)Number(v, "SavedQualityLevel", 0),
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

        // Copie unique des valeurs d'origine ; une valeur deja sauvegardee n'est jamais remplacee.
        static Dictionary<string, string> Backup(string roblox)
        {
            var json = new JavaScriptSerializer();
            var v = File.Exists(BackupFile) ? json.Deserialize<Dictionary<string, string>>(File.ReadAllText(BackupFile)) : new Dictionary<string, string>();
            if (!File.Exists(XmlPath(roblox)) || Names.All(v.ContainsKey)) return v;
            string xml = File.ReadAllText(XmlPath(roblox));
            foreach (string name in Names.Where(n => !v.ContainsKey(n)))
            {
                Match m = Find(xml, name);
                if (m.Success) v[name] = m.Groups[1].Value;
            }
            File.WriteAllText(BackupFile, json.Serialize(v));
            return v;
        }

        static Match Find(string xml, string name)
        {
            return Regex.Match(xml, "<(?:int|token|float) name=\"" + name + "\">([^<]*)</");
        }

        static string Set(string xml, string name, string value)
        {
            Group g = Find(xml, name).Groups[1];
            return g.Success ? xml.Remove(g.Index, g.Length).Insert(g.Index, value) : xml;
        }

        public void Apply(string roblox)
        {
            string file = XmlPath(roblox);
            if (File.Exists(file))
            {
                Backup(roblox);
                string xml = File.ReadAllText(file), x = xml;
                string sens = Sensitivity.ToString("0.###", CultureInfo.InvariantCulture);
                x = Set(x, "FramerateCap", Fps.ToString());
                x = Set(x, "SavedQualityLevel", Quality.ToString());
                x = Set(x, "GraphicsQualityLevel", (Quality <= 1 ? Quality : Quality * 2 + 1).ToString());
                x = Set(x, "MasterVolume", Volume.ToString("0.##", CultureInfo.InvariantCulture));
                x = Set(x, "MouseSensitivity", sens);
                x = Regex.Replace(x, "(<Vector2 name=\"MouseSensitivity(?:First|Third)Person\">\\s*<X>)[^<]*(</X>\\s*<Y>)[^<]*(</Y>)",
                    m => m.Groups[1].Value + sens + m.Groups[2].Value + sens + m.Groups[3].Value);
                if (x != xml) File.WriteAllText(file, x, new UTF8Encoding(false));
            }
            string versions = Path.Combine(roblox, "Versions");
            if (!Directory.Exists(versions)) return;
            foreach (string dir in Directory.GetDirectories(versions).Where(d => File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe"))))
                ApplyFlags(Path.Combine(dir, "ClientSettings", "ClientAppSettings.json"));
        }

        // Uniquement des options de la liste autorisee par Roblox (devforum.roblox.com/t/3966569). null = option retiree.
        void ApplyFlags(string file)
        {
            var wanted = new Dictionary<string, string>
            {
                { "DFFlagTextureQualityOverrideEnabled", LowTextures ? "True" : null },
                { "DFIntTextureQualityOverride", LowTextures ? "0" : null },
                { "DFIntDebugFRMQualityLevelOverride", Quality == 1 ? "1" : null }
            };
            var json = new JavaScriptSerializer();
            var flags = (File.Exists(file) ? json.Deserialize<Dictionary<string, object>>(File.ReadAllText(file)) : null) ?? new Dictionary<string, object>();
            foreach (var kv in wanted)
            {
                if (kv.Value != null) flags[kv.Key] = kv.Value;
                else flags.Remove(kv.Key);
            }
            if (flags.Count == 0) { if (File.Exists(file)) File.Delete(file); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, json.Serialize(flags), new UTF8Encoding(false));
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
            var original = new RoundButton(Lang.T("Mes réglages d'avant"), 180, Ui.Btn) { Left = eco.Right + Ui.S(8), Top = y };
            y += Ui.S(50);
            var note = new Label
            {
                Text = Lang.T("S'applique à tous les comptes, au prochain Roblox lancé depuis l'appli. Ce que tu changes en jeu sera remplacé par ces réglages."),
                Left = Ui.S(20), Top = y, MaximumSize = new Size(width - Ui.S(40), 0), AutoSize = true, ForeColor = Ui.Dim, Font = Ui.F(9)
            };
            y += note.PreferredHeight + Ui.S(16);
            var ok = new RoundButton(Lang.T("Enregistrer"), 130, Ui.Accent) { Top = y, DialogResult = DialogResult.OK };
            ok.Left = width - ok.Width - Ui.S(20);
            var cancel = new RoundButton(Lang.T("Annuler"), 100, Ui.Btn) { Top = y, DialogResult = DialogResult.Cancel };
            cancel.Left = ok.Left - cancel.Width - Ui.S(8);
            Controls.AddRange(new Control[] { textures, text, eco, original, note, cancel, ok });
            AcceptButton = ok;
            CancelButton = cancel;
            ClientSize = new Size(width, y + Ui.S(52));

            eco.Click += (s, e) => { RobloxSettings v = Result; v.Eco(); ShowValues(v); };
            original.Click += (s, e) => ShowValues(RobloxSettings.Original(RobloxSettings.RobloxDir));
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
