using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("Multi-Roblox")]
[assembly: AssemblyProduct("Multi-Roblox")]
[assembly: AssemblyVersion("1.9.0.0")]

namespace MultiRoblox
{
    static class Program
    {
        static readonly string TestDir = Environment.GetEnvironmentVariable("MULTIROBLOX_TEST_DIR");
        public static bool Testing { get { return !string.IsNullOrEmpty(TestDir); } }
        public static readonly string DataDir = !string.IsNullOrEmpty(TestDir) ? TestDir : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MultiRoblox");

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibrary(string path);

        public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(2); } }

        [STAThread]
        static int Main(string[] args)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Directory.CreateDirectory(DataDir);
            if (args.Length == 1 && args[0] == "--holder") return MutexHolder.Run();
            if (args.Length == 1 && args[0] == "--restore") return RobloxSettings.RunRestore();

            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                byte[] raw = Resource(new AssemblyName(e.Name).Name + ".dll");
                return raw == null ? null : Assembly.Load(raw);
            };
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool chosen = Lang.Load();

            string name = MutexHolder.AppName + (string.IsNullOrEmpty(TestDir) ? "" : "_Test");
            bool mine;
            app = new Mutex(true, name, out mine);
            if (!mine)
            {
                CloseOther();
                try { mine = app.WaitOne(5000); }
                catch (AbandonedMutexException) { mine = true; }
            }
            if (!mine)
            {
                MessageBox.Show(Lang.T("Ferme d'abord l'autre fenêtre Multi-Roblox, puis relance."), "Multi-Roblox");
                return 1;
            }
            StartUi(!chosen, args.Contains("--minimized"));
            return 0;
        }

        // La derniere version ouverte remplace celle qui tournait (l'ancienne fermait encore les Roblox entre eux).
        // Les processus gardiens n'ont pas de fenetre : on n'y touche pas.
        static void CloseOther()
        {
            int me = Process.GetCurrentProcess().Id;
            string prefix = string.IsNullOrEmpty(TestDir) ? "Multi-Roblox" : Process.GetCurrentProcess().ProcessName; // "Multi-Roblox (1)" compris
            foreach (Process p in Process.GetProcesses().Where(q => q.ProcessName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                using (p)
                {
                    if (p.Id == me || p.MainWindowHandle == IntPtr.Zero) continue;
                    p.CloseMainWindow();
                    if (!p.WaitForExit(3000)) p.Kill();
                    Thread.Sleep(2500); // le temps que son assistant administrateur s'arrete aussi
                }
        }

        // Separe de Main : les DLL WebView2 ne sont resolues qu'apres l'abonnement a AssemblyResolve.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void StartUi(bool firstRun, bool minimized)
        {
            byte[] raw = Resource("WebView2Loader.dll");
            string dir = Path.Combine(DataDir, "bin");
            string loader = Path.Combine(dir, "WebView2Loader.dll");
            Directory.CreateDirectory(dir);
            if (!File.Exists(loader) || !File.ReadAllBytes(loader).SequenceEqual(raw))
                File.WriteAllBytes(loader, raw);
            LoadLibrary(loader);
            LoginForm.CleanProfiles();
            Updates.CleanOld();
            try { RobloxSettings.CleanUp(); }
            catch (Exception) { /* fichier occupe : on reessaiera a la prochaine ouverture */ }
            if (firstRun)
                using (var f = new LanguageForm(true))
                    if (f.ShowDialog() != DialogResult.OK) return;
            if (Store.Locked)
                using (var f = new PasswordForm(PasswordMode.Unlock, null, false))
                {
                    if (minimized) f.WindowState = FormWindowState.Minimized;
                    if (f.ShowDialog() != DialogResult.OK) return;
                }
            // Propose une seule fois ; ensuite, c'est dans le bouton Securite.
            string asked = Path.Combine(DataDir, "mot-de-passe-propose");
            if (!Store.HasPassword && !File.Exists(asked))
            {
                File.WriteAllText(asked, "");
                using (var f = new PasswordForm(PasswordMode.Create, Store.Load, true)) f.ShowDialog();
            }
            if (!Updates.Asked)
                using (var f = new AskForm(Lang.T("Te prévenir des mises à jour ?"),
                    Lang.T("À chaque ouverture, l'appli demandera à GitHub s'il existe une nouvelle version. GitHub verra ton adresse IP, comme quand tu visites un site. Rien sur toi ni sur tes comptes n'est envoyé."),
                    Lang.T("Oui, me prévenir"), Lang.T("Non merci"), null, null, true))
                    Updates.Enabled = f.ShowDialog() == DialogResult.OK;
            UiContext = new ApplicationContext(new MainForm());
            Application.Run(UiContext);
        }

        static ApplicationContext UiContext;
        static Mutex app;

        // Verrouiller = repartir avec un nouveau processus : les sessions des comptes quittent vraiment la memoire.
        public static void Lock(bool minimized) { Restart(minimized ? "--minimized" : ""); }

        public static void OpenPage(string url) { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }

        public static void Restart(string args)
        {
            app.ReleaseMutex();
            app.Dispose();
            Process.Start(new ProcessStartInfo(Application.ExecutablePath, args) { UseShellExecute = false }).Dispose();
            Environment.Exit(0);
        }

        // Rouvre la fenetre principale, par exemple dans une autre langue, sans relancer l'appli.
        public static void Reopen(MainForm old)
        {
            var next = new MainForm { StartPosition = FormStartPosition.Manual, Bounds = old.WindowState == FormWindowState.Normal ? old.Bounds : old.RestoreBounds, WindowState = old.WindowState };
            UiContext.MainForm = next;
            next.Show();
            old.Close();
        }

        public static byte[] Resource(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) return null;
                var ms = new MemoryStream();
                s.CopyTo(ms);
                return ms.ToArray();
            }
        }
    }

    // ---------------------------------------------------------------- Comptes

    public class Account
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Cookie { get; set; }
    }

    class SessionExpiredException : Exception
    {
        public SessionExpiredException() : base(Lang.T("session expirée, reconnecte ce compte avec « Ajouter un compte »")) { }
    }

    static class RobloxApi
    {
        static readonly HttpClient Http = new HttpClient(new HttpClientHandler { UseCookies = false });

        static HttpRequestMessage Request(HttpMethod method, string url, string cookie)
        {
            var r = new HttpRequestMessage(method, url);
            r.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + cookie);
            r.Headers.Referrer = new Uri("https://www.roblox.com/");
            return r;
        }

        public static async Task<Account> WhoAmI(string cookie)
        {
            using (var resp = await Http.SendAsync(Request(HttpMethod.Get, "https://users.roblox.com/v1/users/authenticated", cookie)))
            {
                if (resp.StatusCode == HttpStatusCode.Unauthorized) throw new SessionExpiredException();
                resp.EnsureSuccessStatusCode();
                var d = Json(await resp.Content.ReadAsStringAsync());
                return new Account
                {
                    Id = Convert.ToInt64(d["id"]),
                    Name = (string)d["name"],
                    DisplayName = (string)d["displayName"],
                    Cookie = cookie
                };
            }
        }

        // Ticket a usage unique, comme celui que le site cree quand on clique sur "Jouer".
        public static async Task<string> Ticket(string cookie)
        {
            string csrf = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var r = Request(HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket", cookie);
                r.Content = new StringContent("", Encoding.UTF8, "application/json");
                r.Headers.TryAddWithoutValidation("RBXAuthenticationNegotiation", "1");
                if (csrf != null) r.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", csrf);
                using (var resp = await Http.SendAsync(r))
                {
                    IEnumerable<string> v;
                    if (resp.IsSuccessStatusCode && resp.Headers.TryGetValues("rbx-authentication-ticket", out v)) return v.First();
                    if (resp.StatusCode == HttpStatusCode.Unauthorized) throw new SessionExpiredException();
                    if (csrf == null && resp.Headers.TryGetValues("x-csrf-token", out v)) { csrf = v.First(); continue; }
                    throw new Exception(Lang.T("Roblox a refusé le lancement (code {0})", (int)resp.StatusCode));
                }
            }
            throw new Exception(Lang.T("Roblox a refusé le lancement"));
        }

        public static async Task<Image> Avatar(long id)
        {
            string body = await Http.GetStringAsync("https://thumbnails.roblox.com/v1/users/avatar-headshot?userIds=" + id + "&size=150x150&format=Png");
            var data = (System.Collections.ArrayList)Json(body)["data"];
            if (data.Count == 0) return null;
            string url = ((Dictionary<string, object>)data[0])["imageUrl"] as string;
            if (string.IsNullOrEmpty(url)) return null;
            return Image.FromStream(new MemoryStream(await Http.GetByteArrayAsync(url)));
        }

        static readonly Dictionary<string, Image> Pictures = new Dictionary<string, Image>();

        public static async Task<Image> Picture(string url)
        {
            Image img;
            if (Pictures.TryGetValue(url, out img)) return img;
            return Pictures[url] = Image.FromStream(new MemoryStream(await Http.GetByteArrayAsync(url)));
        }

        public static async Task<List<Game>> Favorites(Account a)
        {
            using (var resp = await Http.SendAsync(Request(HttpMethod.Get, "https://games.roblox.com/v2/users/" + a.Id + "/favorite/games?limit=50&sortOrder=Desc", a.Cookie)))
            {
                if (resp.StatusCode == HttpStatusCode.Unauthorized) throw new SessionExpiredException();
                resp.EnsureSuccessStatusCode();
                return Data(await resp.Content.ReadAsStringAsync())
                    .Where(d => d["rootPlace"] != null)
                    .Select(d => new Game { PlaceId = Convert.ToString(((Dictionary<string, object>)d["rootPlace"])["id"]), Name = (string)d["name"] })
                    .ToList();
            }
        }

        public static async Task<Dictionary<string, string>> GameIcons(IEnumerable<string> placeIds)
        {
            string body = await Http.GetStringAsync("https://thumbnails.roblox.com/v1/places/gameicons?placeIds=" + string.Join(",", placeIds) + "&size=150x150&format=Png&isCircular=false");
            return Data(body).Where(d => !string.IsNullOrEmpty(d["imageUrl"] as string))
                .ToDictionary(d => Convert.ToString(d["targetId"]), d => (string)d["imageUrl"]);
        }

        public static async Task<string> GameName(string placeId)
        {
            object universe = Json(await Http.GetStringAsync("https://apis.roblox.com/universes/v1/places/" + placeId + "/universe"))["universeId"];
            if (universe == null) return null;
            return Data(await Http.GetStringAsync("https://games.roblox.com/v1/games?universeIds=" + universe)).Select(d => (string)d["name"]).FirstOrDefault();
        }

        static IEnumerable<Dictionary<string, object>> Data(string body)
        {
            return ((System.Collections.ArrayList)Json(body)["data"]).Cast<Dictionary<string, object>>();
        }

        static Dictionary<string, object> Json(string s)
        {
            return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(s);
        }

        public static string LaunchUri(string ticket, string placeId)
        {
            string tracker = new Random(Guid.NewGuid().GetHashCode()).Next(100000000, 999999999).ToString();
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string uri = "roblox-player:1+launchmode:" + (placeId == null ? "app" : "play")
                + "+gameinfo:" + ticket + "+launchtime:" + now;
            if (placeId != null)
                uri += "+placelauncherurl:" + Uri.EscapeDataString(
                    "https://www.roblox.com/Game/PlaceLauncher.ashx?request=RequestGame&browserTrackerId=" + tracker
                    + "&placeId=" + placeId + "&isPlayTogetherGame=false");
            return uri + "+browsertrackerid:" + tracker + "+robloxLocale:" + Lang.RobloxLocale + "+gameLocale:" + Lang.RobloxLocale + "+channel:+LaunchExp:InApp";
        }

        // Accepte un ID ou un lien roblox.com/games/123/... ; null = champ vide.
        public static bool TryParsePlace(string text, out string placeId)
        {
            placeId = null;
            text = text.Trim();
            if (text == "") return true;
            Match m = Regex.Match(text, @"^(\d{1,19})$|roblox\.com/(?:[a-z-]+/)?games/(\d{1,19})", RegexOptions.IgnoreCase);
            if (!m.Success) return false;
            placeId = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
            return true;
        }
    }

    // La connexion se fait sur la vraie page roblox.com ; l'appli ne voit jamais le mot de passe.
    class LoginForm : Form
    {
        static readonly string Profiles = Path.Combine(Program.DataDir, "login");
        readonly string profile = Path.Combine(Profiles, Guid.NewGuid().ToString("N"));
        readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill };
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1000 };
        bool checking;
        public Account Result;

        public static void CleanProfiles()
        {
            try { if (Directory.Exists(Profiles)) Directory.Delete(Profiles, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public LoginForm()
        {
            Text = Lang.T("Connexion à Roblox");
            ClientSize = new Size(Ui.S(520), Ui.S(720));
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Ui.Back;
            ShowInTaskbar = false;
            Ui.DarkTitle(this);
            Controls.Add(web);
            timer.Tick += Check;
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                var env = await CoreWebView2Environment.CreateAsync(null, profile, new CoreWebView2EnvironmentOptions { Language = Lang.Locale });
                await web.EnsureCoreWebView2Async(env);
                web.CoreWebView2.SourceChanged += (s, a) => Text = Lang.T("Connexion à Roblox") + " - " + new Uri(web.CoreWebView2.Source).Host;
                web.CoreWebView2.Navigate("https://www.roblox.com/login");
                timer.Start();
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                MessageBox.Show(this, Lang.T("La page de connexion ne s'ouvre pas : {0}", ex.Message), "Multi-Roblox");
                Close();
            }
        }

        async void Check(object sender, EventArgs e)
        {
            if (checking) return;
            checking = true;
            try
            {
                var cookies = await web.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com/");
                var c = cookies.FirstOrDefault(x => x.Name == ".ROBLOSECURITY");
                if (c == null) return;
                Account a = await RobloxApi.WhoAmI(c.Value);
                if (IsDisposed || Result != null) return;
                Result = a;
                timer.Stop();
                web.CoreWebView2.CookieManager.DeleteAllCookies(); // la session ne reste que dans le fichier chiffre
                DialogResult = DialogResult.OK;
            }
            catch (Exception) { /* pas encore connecte ou reseau coupe : on reessaie a la prochaine seconde */ }
            finally { checking = false; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Dispose(); web.Dispose(); CleanLater(profile); }
            base.Dispose(disposing);
        }

        // WebView2 garde ses fichiers ouverts quelques secondes apres la fermeture.
        static async void CleanLater(string dir)
        {
            for (int i = 0; i < 10; i++)
            {
                await Task.Delay(1000);
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); return; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
