using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MultiRoblox
{
    class Update
    {
        public string Version, Url, Sha256;
    }

    // Mises a jour depuis les releases GitHub du projet. Rien n'est contacte sans l'accord de l'utilisateur,
    // et la demande ne contient aucune information sur lui, ses comptes ou sa version.
    static class Updates
    {
        const string LatestUrl = "https://api.github.com/repos/ninjalloff/Multi-Roblox/releases/latest";
        const string DownloadPrefix = "https://github.com/ninjalloff/Multi-Roblox/releases/download/";
        public const string Page = "https://github.com/ninjalloff/Multi-Roblox/releases/latest";
        const string AssetName = "Multi-Roblox.exe";
        static readonly string FilePath = Path.Combine(Program.DataDir, "mises-a-jour.txt");

        public static bool Asked { get { return File.Exists(FilePath); } }

        public static bool Enabled
        {
            get
            {
                try { return Asked && File.ReadAllText(FilePath).Trim() == "oui"; }
                catch (IOException) { return false; }
            }
            set { File.WriteAllText(FilePath, value ? "oui" : "non"); }
        }

        static HttpClient Client(int seconds)
        {
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(seconds), MaxResponseContentBufferSize = 50 * 1024 * 1024 };
            c.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Multi-Roblox"); // exige par GitHub
            return c;
        }

        // null = deja a jour.
        public static async Task<Update> Find()
        {
            string body;
            using (HttpClient c = Client(15)) body = await c.GetStringAsync(LatestUrl);
            var release = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(body);
            Version latest;
            if (!Version.TryParse(((string)release["tag_name"]).TrimStart('v'), out latest) || latest <= Assembly.GetExecutingAssembly().GetName().Version) return null;
            var asset = ((System.Collections.ArrayList)release["assets"]).Cast<Dictionary<string, object>>().FirstOrDefault(a => (string)a["name"] == AssetName);
            if (asset == null) return null; // release creee, mais GitHub compile encore le .exe
            object digest;
            asset.TryGetValue("digest", out digest);
            string sha = digest as string, url = (string)asset["browser_download_url"];
            if (sha == null || !sha.StartsWith("sha256:") || !url.StartsWith(DownloadPrefix, StringComparison.Ordinal)) return null;
            return new Update { Version = latest.ToString(), Url = url, Sha256 = sha.Substring(7) };
        }

        // Remplace le .exe en cours : un .exe ouvert ne peut pas etre ecrase, mais il peut etre renomme.
        public static async Task Install(Update u)
        {
            byte[] data;
            using (HttpClient c = Client(180)) data = await c.GetByteArrayAsync(u.Url);
            string sha;
            using (SHA256 h = SHA256.Create()) sha = BitConverter.ToString(h.ComputeHash(data)).Replace("-", "");
            if (!sha.Equals(u.Sha256, StringComparison.OrdinalIgnoreCase)) throw new Exception(Lang.T("le fichier téléchargé est abîmé"));

            string exe = Application.ExecutablePath, fresh = exe + ".new", old = exe + ".v" + Program.Version + ".old";
            File.WriteAllBytes(fresh, data);
            if (File.Exists(old)) File.Delete(old);
            File.Move(exe, old);
            try { File.Move(fresh, exe); }
            catch { File.Move(old, exe); throw; }
        }

        // L'ancien .exe reste utilise par le gardien tant que des Roblox sont ouverts : on reessaie a chaque ouverture.
        public static void CleanOld()
        {
            string exe = Application.ExecutablePath;
            try
            {
                foreach (string f in Directory.GetFiles(Path.GetDirectoryName(exe), Path.GetFileName(exe) + ".v*.old")) File.Delete(f);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    // Une question, deux boutons.
    class AskForm : Form
    {
        public AskForm(string title, string text, string yes, string no, string linkText, string link, bool atStart)
        {
            Text = "Multi-Roblox";
            BackColor = Ui.Back;
            ForeColor = Ui.Text;
            Font = Ui.F(9.5f);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = atStart;
            StartPosition = atStart ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            Ui.DarkTitle(this);

            int width = Ui.S(400), y = Ui.S(20);
            var head = new Label { Text = title, Left = Ui.S(20), Top = y, MaximumSize = new Size(width - Ui.S(40), 0), AutoSize = true, Font = Ui.F(14, FontStyle.Bold) };
            y += head.PreferredHeight + Ui.S(12);
            var body = new Label { Text = text, Left = Ui.S(20), Top = y, MaximumSize = new Size(width - Ui.S(40), 0), AutoSize = true, ForeColor = Ui.Dim, Font = Font };
            y += body.PreferredHeight + Ui.S(12);
            Controls.AddRange(new Control[] { head, body });
            if (link != null)
            {
                var l = new LinkLabel { Text = linkText, Left = Ui.S(20), Top = y, AutoSize = true, Font = Font, LinkColor = Color.FromArgb(120, 150, 255), ActiveLinkColor = Ui.Text };
                l.LinkClicked += (s, e) => Program.OpenPage(link);
                Controls.Add(l);
                y += l.PreferredHeight + Ui.S(12);
            }
            y += Ui.S(8);
            var ok = new RoundButton(yes, 130, Ui.Accent) { Top = y, DialogResult = DialogResult.OK };
            ok.Left = width - ok.Width - Ui.S(20);
            var cancel = new RoundButton(no, 100, Ui.Btn) { Top = y, DialogResult = DialogResult.Cancel };
            cancel.Left = ok.Left - cancel.Width - Ui.S(8);
            Controls.AddRange(new Control[] { ok, cancel });
            ActiveControl = ok;
            AcceptButton = ok;
            CancelButton = cancel;
            ClientSize = new Size(width, y + Ui.S(52));
        }
    }
}
