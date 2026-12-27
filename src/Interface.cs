using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MultiRoblox
{
    static class Ui
    {
        public static readonly Color Back = Color.FromArgb(24, 25, 28);
        public static readonly Color Row = Color.FromArgb(35, 37, 41);
        public static readonly Color RowOn = Color.FromArgb(40, 52, 74);
        public static readonly Color Btn = Color.FromArgb(54, 57, 63);
        public static readonly Color Accent = Color.FromArgb(51, 95, 255);
        public static readonly Color Text = Color.FromArgb(240, 241, 243);
        public static readonly Color Dim = Color.FromArgb(160, 164, 172);
        static readonly float Scale = GetScale();

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string ids);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int size);

        static float GetScale() { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f; }
        public static int S(int v) { return (int)Math.Round(v * Scale); }
        public static Font F(float size, FontStyle st = FontStyle.Regular) { return new Font("Segoe UI", size, st); }

        public static Bitmap Logo(int size)
        {
            var b = new Bitmap(S(size), S(size));
            using (Image full = Image.FromStream(new MemoryStream(Program.Resource("logo.png"))))
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; // reduction nette
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(full, 0, 0, b.Width, b.Height);
            }
            return b;
        }

        public static void DarkScroll(Control c) { c.HandleCreated += (s, e) => SetWindowTheme(c.Handle, "DarkMode_Explorer", null); }
        public static void DarkTitle(Form f) { f.HandleCreated += (s, e) => { int on = 1; DwmSetWindowAttribute(f.Handle, 20, ref on, 4); }; }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, RectangleF r, float radius, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (var p = Round(r, radius))
            using (var b = new SolidBrush(c)) g.FillPath(b, p);
        }

        // Couleur visible dans les coins d'un controle arrondi.
        public static Color Behind(Control c)
        {
            for (Control p = c.Parent; p != null; p = p.Parent)
            {
                var r = p as RoundPanel;
                if (r != null) return r.Fill;
                if (p.BackColor.A == 255) return p.BackColor;
            }
            return Back;
        }

        public static void Picture(Graphics g, Image img, Rectangle r, float radius)
        {
            Fill(g, r, radius, Btn);
            if (img == null) return;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using (var scaled = new Bitmap(img, r.Size))
            using (var brush = new TextureBrush(scaled))
            using (var p = Round(r, radius))
            {
                brush.TranslateTransform(r.X, r.Y);
                g.FillPath(brush, p);
            }
        }
    }

    class RoundButton : Button
    {
        Color fill;
        bool hover;
        public Color Fill { get { return fill; } set { fill = value; Invalidate(); } }

        public RoundButton(string text, int width, Color color)
        {
            Text = text; Height = Ui.S(36); fill = color;
            ForeColor = Ui.Text; Font = Ui.F(9.5f, FontStyle.Bold); Cursor = Cursors.Hand;
            Width = Math.Max(Ui.S(width), TextRenderer.MeasureText(text, Font).Width + Ui.S(16)); // selon la langue
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Ui.Behind(this));
            Color c = !Enabled ? Ui.Row : hover ? ControlPaint.Light(fill, 0.25f) : fill;
            Ui.Fill(e.Graphics, ClientRectangle, Ui.S(10), c);
            if (Focused && ShowFocusCues)
                using (var p = Ui.Round(new RectangleF(2, 2, Width - 4, Height - 4), Ui.S(8)))
                using (var pen = new Pen(Ui.Text)) e.Graphics.DrawPath(pen, p);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : Color.FromArgb(120, 124, 132),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    class RoundCheck : CheckBox
    {
        public RoundCheck()
        {
            Width = Height = Ui.S(24);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Ui.Behind(this));
            Ui.Fill(g, ClientRectangle, Ui.S(7), Focused && ShowFocusCues ? Ui.Text : Checked ? Ui.Accent : Ui.Dim);
            var inner = new RectangleF(2, 2, Width - 4, Height - 4);
            Ui.Fill(g, inner, Ui.S(5), Checked ? Ui.Accent : Ui.Row);
            if (!Checked) return;
            using (var pen = new Pen(Color.White, Ui.S(3)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(Width * .27f, Height * .52f), new PointF(Width * .43f, Height * .68f), new PointF(Width * .73f, Height * .34f) });
        }
    }

    class RoundPanel : Panel
    {
        Color fill = Ui.Row;
        public Color Fill { get { return fill; } set { fill = value; Invalidate(true); } }
        public RoundPanel() { DoubleBuffered = true; ResizeRedraw = true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Ui.Behind(this));
            Ui.Fill(e.Graphics, ClientRectangle, Ui.S(12), fill);
        }
    }

    class RoundPicture : Control
    {
        Image image;
        public Image Image { get { return image; } set { image = value; Invalidate(); } }
        public RoundPicture() { DoubleBuffered = true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Ui.Behind(this));
            Ui.Picture(e.Graphics, image, ClientRectangle, Ui.S(10));
        }
    }

    // ---------------------------------------------------------------- Comptes

    class AccountRow : RoundPanel
    {
        public readonly Account Account;
        public event Action<AccountRow> LaunchClicked, DeleteClicked;
        public event Action SelectionChanged;
        readonly RoundCheck check;
        readonly RoundPicture pic;
        readonly Label state;

        public bool Selected { get { return check.Checked; } }

        public AccountRow(Account a)
        {
            Account = a;
            Height = Ui.S(68);
            Margin = new Padding(0, 0, 0, Ui.S(8));

            check = new RoundCheck { Left = Ui.S(14), Top = Ui.S(22), AccessibleName = Lang.T("Sélectionner {0}", a.Name) };
            pic = new RoundPicture { Left = Ui.S(50), Top = Ui.S(10), Width = Ui.S(48), Height = Ui.S(48) };
            var name = new Label { Text = a.DisplayName, Left = Ui.S(108), Top = Ui.S(12), Height = Ui.S(24), BackColor = Color.Transparent, ForeColor = Ui.Text, Font = Ui.F(11, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false };
            state = new Label { Text = "@" + a.Name, Left = Ui.S(108), Top = Ui.S(36), Height = Ui.S(20), BackColor = Color.Transparent, ForeColor = Ui.Dim, Font = Ui.F(9), AutoEllipsis = true, UseMnemonic = false };
            var launch = new RoundButton(Lang.T("Lancer"), 90, Ui.Accent);
            var del = new RoundButton(Lang.T("Retirer"), 80, Ui.Btn);
            Controls.AddRange(new Control[] { check, pic, name, state, launch, del });
            Resize += (s, e) =>
            {
                del.Left = Width - del.Width - Ui.S(14);
                launch.Left = del.Left - launch.Width - Ui.S(8);
                del.Top = launch.Top = Ui.S(16);
                name.Width = state.Width = launch.Left - name.Left - Ui.S(10);
            };

            check.CheckedChanged += (s, e) =>
            {
                Fill = check.Checked ? Ui.RowOn : Ui.Row;
                if (SelectionChanged != null) SelectionChanged();
            };
            launch.Click += (s, e) => LaunchClicked(this);
            del.Click += (s, e) => DeleteClicked(this);
            foreach (Control c in new Control[] { this, pic, name, state })
            {
                c.MouseClick += (s, e) => check.Checked = !check.Checked;
                c.MouseDoubleClick += (s, e) => LaunchClicked(this);
            }
        }

        public void SetState(string text) { state.Text = "@" + Account.Name + "  ·  " + text; }

        public async void LoadAvatar()
        {
            try
            {
                Image img = await RobloxApi.Avatar(Account.Id);
                if (!IsDisposed) pic.Image = img;
            }
            catch (Exception) { /* simple decoration : sans image, la ligne reste utilisable */ }
        }
    }

    // ---------------------------------------------------------------- Jeux

    public class Game
    {
        public string PlaceId { get; set; }
        public string Name { get; set; }
    }

    static class Recents
    {
        static readonly string FilePath = Path.Combine(Program.DataDir, "recents.json");

        public static List<Game> Load()
        {
            try { return File.Exists(FilePath) ? new JavaScriptSerializer().Deserialize<List<Game>>(File.ReadAllText(FilePath)) : new List<Game>(); }
            catch (Exception) { return new List<Game>(); /* un historique abime ne doit pas empecher l'appli de s'ouvrir */ }
        }

        public static void Add(Game g)
        {
            List<Game> all = Load().Where(x => x.PlaceId != g.PlaceId).ToList();
            all.Insert(0, g);
            File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(all.Take(20)));
        }
    }

    class GameTile : Control
    {
        public readonly Game Game;
        Image image;
        bool on, hover;
        public Image Image { set { image = value; Invalidate(); } }
        public bool On { get { return on; } set { on = value; Invalidate(); } }

        public GameTile(Game g)
        {
            Game = g;
            Size = new Size(Ui.S(96), Ui.S(116));
            Margin = new Padding(0, 0, Ui.S(8), 0);
            Font = Ui.F(8.25f);
            Cursor = Cursors.Hand;
            AccessibleName = g.Name;
            DoubleBuffered = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Ui.Behind(this));
            Ui.Fill(g, ClientRectangle, Ui.S(12), on ? Ui.Accent : hover ? Ui.Btn : Ui.Row);
            Ui.Picture(g, image, new Rectangle(Ui.S(12), Ui.S(8), Ui.S(72), Ui.S(72)), Ui.S(10));
            TextRenderer.DrawText(g, Game.Name, Font, new Rectangle(Ui.S(6), Ui.S(82), Width - Ui.S(12), Ui.S(32)), Ui.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ---------------------------------------------------------------- Fenetre principale

    class MainForm : Form
    {
        readonly List<Account> accounts;
        readonly Launcher launcher = new Launcher();
        readonly WindowGrid grid = new WindowGrid();
        readonly FlowLayoutPanel list, tiles;
        readonly Panel top;
        readonly RoundPanel gameBox;
        readonly TextBox game;
        readonly Label status, empty, updates;
        readonly RoundButton add, launchSel, launchAll, tidy, modeHome, modeGame, srcRecent, srcFav, settings, language, security;
        bool busy, playGame, following;
        int tileRequest;

        IEnumerable<AccountRow> Rows { get { return list.Controls.OfType<AccountRow>(); } }

        public MainForm()
        {
            Text = "Multi-Roblox " + Program.Version;
            BackColor = Ui.Back;
            ForeColor = Ui.Text;
            Font = Ui.F(9.5f);
            ClientSize = new Size(Ui.S(680), Ui.S(680));
            MinimumSize = new Size(Ui.S(640), Ui.S(560));
            StartPosition = FormStartPosition.CenterScreen;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Ui.DarkTitle(this);

            top = new Panel { Dock = DockStyle.Top };
            var logo = new PictureBox { Left = Ui.S(20), Top = Ui.S(14), Width = Ui.S(40), Height = Ui.S(40), Image = Ui.Logo(40) };
            var title = new Label { Text = "Multi-Roblox", Left = Ui.S(68), Top = Ui.S(9), AutoSize = true, Font = Ui.F(16, FontStyle.Bold) };
            updates = new Label { Text = "v" + Program.Version + "  ·  " + Lang.T("Mises à jour") + " ▾", Left = Ui.S(70), Top = Ui.S(42), AutoSize = true, ForeColor = Ui.Dim, Font = Ui.F(8.5f), Cursor = Cursors.Hand };
            updates.Click += (s, e) => UpdateMenu();
            add = new RoundButton(Lang.T("+ Ajouter un compte"), 170, Ui.Btn) { Top = Ui.S(16) };

            language = new RoundButton(Lang.Code.ToUpperInvariant() + " ▾", 64, Ui.Btn) { Top = Ui.S(16), AccessibleName = Lang.T("Langue") };
            language.Click += (s, e) => PickLanguage();
            security = new RoundButton(Lang.T("Sécurité"), 90, Ui.Btn) { Top = Ui.S(16) };
            security.Click += (s, e) => SecurityMenu();
            
            modeHome = new RoundButton(Lang.T("Accueil Roblox"), 150, Ui.Accent) { Left = Ui.S(20), Top = Ui.S(70) };
            modeGame = new RoundButton(Lang.T("Un jeu"), 110, Ui.Btn) { Left = modeHome.Right + Ui.S(8), Top = Ui.S(70) };

            settings = new RoundButton(Lang.T("Réglages Roblox"), 160, Ui.Btn) { Top = Ui.S(70) };
            settings.Click += (s, e) => EditSettings();

            gameBox = new RoundPanel { Left = Ui.S(20), Top = Ui.S(116), Height = Ui.S(38), Cursor = Cursors.IBeam };
            var hint = new Label { Text = Lang.T("Lien ou ID du jeu"), Left = Ui.S(12), Top = Ui.S(10), AutoSize = true, BackColor = Color.Transparent, ForeColor = Ui.Dim };
            game = new TextBox { Left = hint.Left + TextRenderer.MeasureText(hint.Text, Font).Width + Ui.S(8), Top = Ui.S(9), BorderStyle = BorderStyle.None, BackColor = Ui.Row, ForeColor = Ui.Text, Font = Ui.F(10), AccessibleName = Lang.T("Lien ou ID du jeu") };
            gameBox.Controls.AddRange(new Control[] { hint, game });
            gameBox.Click += (s, e) => game.Focus();
            hint.Click += (s, e) => game.Focus();
            srcRecent = new RoundButton(Lang.T("Récents"), 100, Ui.Accent) { Left = Ui.S(20), Top = Ui.S(162) };
            srcFav = new RoundButton(Lang.T("Favoris") + " ▾", 230, Ui.Btn) { Left = srcRecent.Right + Ui.S(8), Top = Ui.S(162) };
            tiles = new FlowLayoutPanel { Left = Ui.S(20), Top = Ui.S(206), Height = Ui.S(136), AutoScroll = true, WrapContents = false };
            Ui.DarkScroll(tiles);
            top.Controls.AddRange(new Control[] { logo, title, updates, security, language, add, modeHome, modeGame, settings, gameBox, srcRecent, srcFav, tiles });
            top.Resize += (s, e) =>
            {
                add.Left = top.Width - add.Width - Ui.S(20);
                language.Left = add.Left - language.Width - Ui.S(8);
                security.Left = language.Left - security.Width - Ui.S(8);
                settings.Left = top.Width - settings.Width - Ui.S(20);
                gameBox.Width = tiles.Width = top.Width - Ui.S(40);
                game.Width = gameBox.Width - game.Left - Ui.S(12);
            };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = Ui.S(92) };
            status = new Label { Left = Ui.S(20), Top = Ui.S(8), Height = Ui.S(22), ForeColor = Ui.Dim, AutoEllipsis = true, UseMnemonic = false };
            launchSel = new RoundButton(Lang.T("Lancer la sélection") + " (99)", 200, Ui.Accent) { Left = Ui.S(20), Top = Ui.S(38) };
            launchAll = new RoundButton(Lang.T("Tout lancer"), 130, Ui.Btn) { Left = launchSel.Right + Ui.S(8), Top = Ui.S(38) };
            tidy = new RoundButton(Lang.T("Ranger les fenêtres"), 170, Ui.Btn) { Top = Ui.S(38) };
            bottom.Controls.AddRange(new Control[] { status, launchSel, launchAll, tidy });
            bottom.Resize += (s, e) => { status.Width = bottom.Width - Ui.S(40); tidy.Left = bottom.Width - tidy.Width - Ui.S(20); };

            list = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(Ui.S(20), Ui.S(8), Ui.S(20), 0) };
            Ui.DarkScroll(list);
            empty = new Label { Text = Lang.T("Aucun compte pour l'instant.\nClique sur « + Ajouter un compte » pour te connecter."), ForeColor = Ui.Dim, Font = Ui.F(10.5f), AutoSize = true, Margin = new Padding(0, Ui.S(20), 0, 0) };
            list.Controls.Add(empty);
            list.Resize += (s, e) => FitRows();

            Controls.Add(list);
            Controls.Add(top);
            Controls.Add(bottom);

            add.Click += (s, e) => AddAccount();
            launchSel.Click += async (s, e) => await LaunchRows(Rows.Where(r => r.Selected).ToList());
            launchAll.Click += async (s, e) => await LaunchRows(Rows.ToList());
            tidy.Click += (s, e) => { if (grid.Arrange(ScreenArea()) == 0) status.Text = Lang.T("Aucune fenêtre Roblox ouverte."); };
            modeHome.Click += (s, e) => SetMode(false);
            modeGame.Click += (s, e) => { SetMode(true); if (tiles.Controls.Count == 0) ShowRecents(); };
            srcRecent.Click += (s, e) => ShowRecents();
            srcFav.Click += (s, e) => PickFavorites();
            game.TextChanged += (s, e) => MarkTile();

            autoLock.Tick += (s, e) => CheckLock();

            try { accounts = Store.Load(); }
            catch (Exception ex)
            {
                accounts = new List<Account>();
                MessageBox.Show(Lang.T("Impossible de lire les comptes enregistrés : {0}", ex.Message), Text);
            }
            foreach (Account a in accounts) AddRow(a);
            SetMode(false);
            UpdateUi();
        }

        // ---- Verrouillage automatique : 10 minutes sans utiliser l'appli (jouer a Roblox ne compte pas).

        const int LockMinutes = 10;
        readonly Timer autoLock = new Timer { Interval = 15000 };
        DateTime lastUse = DateTime.UtcNow;
        Point lastMouse;

        void CheckLock()
        {
            bool front = ActiveForm != null && Cursor.Position != lastMouse;
            lastMouse = Cursor.Position;
            if (front || busy || !Store.HasPassword) { lastUse = DateTime.UtcNow; return; }
            if (DateTime.UtcNow - lastUse < TimeSpan.FromMinutes(LockMinutes) || OwnedForms.Length > 0) return;
            autoLock.Stop();
            Program.Lock(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) autoLock.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); MutexHolder.Start(); autoLock.Start(); CheckUpdates(); }

        Rectangle ScreenArea() { return Screen.FromControl(this).WorkingArea; }

        void SetMode(bool toGame)
        {
            playGame = toGame;
            modeHome.Fill = toGame ? Ui.Btn : Ui.Accent;
            modeGame.Fill = toGame ? Ui.Accent : Ui.Btn;
            gameBox.Visible = srcRecent.Visible = srcFav.Visible = tiles.Visible = toGame;
            top.Height = Ui.S(toGame ? 346 : 116);
        }

        // ---- Jeux

        void ShowRecents()
        {
            srcRecent.Fill = Ui.Accent;
            srcFav.Fill = Ui.Btn;
            tileRequest++;
            ShowGames(Recents.Load(), Lang.T("Les jeux que tu lances d'ici apparaîtront ici."));
        }

        void PickFavorites()
        {
            var menu = new ContextMenuStrip { ShowImageMargin = false, BackColor = Ui.Row, ForeColor = Ui.Text, Font = Font };
            foreach (Account a in accounts)
            {
                Account account = a;
                menu.Items.Add(new ToolStripMenuItem(a.DisplayName.Replace("&", "&&"), null, async (s, e) => await ShowFavorites(account)) { ForeColor = Ui.Text });
            }
            if (accounts.Count == 0) menu.Items.Add(new ToolStripMenuItem(Lang.T("Ajoute d'abord un compte")) { Enabled = false });
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(srcFav, 0, srcFav.Height + Ui.S(4));
        }

        async Task ShowFavorites(Account a)
        {
            srcRecent.Fill = Ui.Btn;
            srcFav.Fill = Ui.Accent;
            srcFav.Text = Lang.T("Favoris de {0}", a.DisplayName) + " ▾";
            int request = ++tileRequest;
            ShowGames(new List<Game>(), Lang.T("Chargement..."));
            List<Game> games = null;
            string message = Lang.T("Aucun favori sur ce compte.");
            try { games = await RobloxApi.Favorites(a); }
            catch (Exception ex) { message = Lang.T("Favoris indisponibles : {0}", ex.Message); }
            if (request == tileRequest && !IsDisposed) ShowGames(games ?? new List<Game>(), message);
        }

        async void ShowGames(List<Game> games, string ifEmpty)
        {
            tiles.SuspendLayout();
            foreach (Control c in tiles.Controls.Cast<Control>().ToList()) c.Dispose();
            if (games.Count == 0)
                tiles.Controls.Add(new Label { Text = ifEmpty, AutoSize = true, ForeColor = Ui.Dim, Margin = new Padding(0, Ui.S(12), 0, 0), UseMnemonic = false });
            foreach (Game g in games)
            {
                var t = new GameTile(g);
                t.Click += (s, e) => game.Text = t.Game.PlaceId;
                tiles.Controls.Add(t);
            }
            tiles.ResumeLayout();
            MarkTile();
            if (games.Count == 0) return;
            try
            {
                Dictionary<string, string> urls = await RobloxApi.GameIcons(games.Select(g => g.PlaceId));
                foreach (GameTile t in tiles.Controls.OfType<GameTile>().Where(x => games.Contains(x.Game)).ToList())
                {
                    string url;
                    if (!urls.TryGetValue(t.Game.PlaceId, out url)) continue;
                    Image img = await RobloxApi.Picture(url);
                    if (!t.IsDisposed) t.Image = img;
                }
            }
            catch (Exception) { /* icones absentes : le nom du jeu suffit */ }
        }

        void MarkTile()
        {
            string id;
            RobloxApi.TryParsePlace(game.Text, out id);
            foreach (GameTile t in tiles.Controls.OfType<GameTile>()) t.On = t.Game.PlaceId == id;
        }

        async void Remember(string placeId)
        {
            GameTile known = tiles.Controls.OfType<GameTile>().FirstOrDefault(t => t.Game.PlaceId == placeId);
            string name = known != null ? known.Game.Name : null;
            try
            {
                if (name == null) name = await RobloxApi.GameName(placeId);
            }
            catch (Exception) { /* nom introuvable : on garde l'ID */ }
            Recents.Add(new Game { PlaceId = placeId, Name = name ?? Lang.T("Jeu {0}", placeId) });
            if (!IsDisposed && srcRecent.Fill == Ui.Accent) ShowRecents();
        }

        // ---- Comptes

        void FitRows()
        {
            foreach (AccountRow r in Rows) r.Width = list.ClientSize.Width - list.Padding.Horizontal;
        }

        void AddRow(Account a)
        {
            var row = new AccountRow(a);
            row.LaunchClicked += async r => await LaunchRows(new List<AccountRow> { r });
            row.DeleteClicked += Remove;
            row.SelectionChanged += UpdateUi;
            list.Controls.Add(row);
            FitRows();
            row.LoadAvatar();
        }

        void UpdateUi()
        {
            int n = Rows.Count(r => r.Selected);
            empty.Visible = accounts.Count == 0;
            launchSel.Text = Lang.T("Lancer la sélection") + (n == 0 ? "" : " (" + n + ")");
            launchSel.Enabled = !busy && n > 0;
            launchAll.Enabled = !busy && accounts.Count > 0;
            add.Enabled = language.Enabled = security.Enabled = !busy;
        }

        void AddAccount()
        {
            using (var f = new LoginForm())
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                Account a = f.Result;
                AccountRow old = Rows.FirstOrDefault(r => r.Account.Id == a.Id);
                if (old != null) { accounts.Remove(old.Account); old.Dispose(); }
                accounts.Add(a);
                Store.Save(accounts);
                AddRow(a);
                status.Text = old == null ? Lang.T("{0} ajouté.", a.DisplayName) : Lang.T("{0} reconnecté.", a.DisplayName);
                UpdateUi();
            }
        }

        void Remove(AccountRow row)
        {
            if (busy) return;
            if (MessageBox.Show(Lang.T("Retirer {0} de la liste ?\nLe compte Roblox n'est pas supprimé.", row.Account.Name), Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            accounts.Remove(row.Account);
            Store.Save(accounts);
            row.Dispose();
            UpdateUi();
        }

        // ---- Mises a jour

        static bool updateChecked;

        async void CheckUpdates()
        {
            if (updateChecked || !Updates.Enabled) return;
            updateChecked = true; // une seule fois par ouverture, meme apres un changement de langue
            Update u;
            try { u = await Updates.Find(); }
            catch (Exception) { return; /* pas de reseau ou GitHub indisponible : on reessaiera a la prochaine ouverture */ }
            // On ne derange pas pendant un lancement ou une autre question.
            while (!IsDisposed && u != null && (busy || !CanFocus || OwnedForms.Length > 0)) await Task.Delay(1000);
            if (u != null && !IsDisposed) await OfferUpdate(u);
        }

        void UpdateMenu()
        {
            if (busy) return;
            var menu = new ContextMenuStrip { ShowImageMargin = false, BackColor = Ui.Row, ForeColor = Ui.Text, Font = Font };
            menu.Items.Add(new ToolStripMenuItem(Lang.T("Chercher une mise à jour"), null, async (s, e) => await SearchUpdate()) { ForeColor = Ui.Text });
            bool on = Updates.Enabled;
            menu.Items.Add(new ToolStripMenuItem(Lang.T(on ? "Ne plus me prévenir" : "Me prévenir à l'ouverture"), null, (s, e) =>
            {
                Updates.Enabled = !on;
                status.Text = Lang.T(on ? "L'appli ne cherchera plus de mises à jour." : "L'appli cherchera les mises à jour à l'ouverture.");
            }) { ForeColor = Ui.Text });
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(updates, 0, updates.Height + Ui.S(4));
        }

        async Task SearchUpdate()
        {
            status.Text = Lang.T("Recherche d'une mise à jour...");
            try
            {
                Update u = await Updates.Find();
                if (IsDisposed) return;
                status.Text = u == null ? Lang.T("Tu as déjà la dernière version.") : "";
                if (u != null && !busy) await OfferUpdate(u);
            }
            catch (Exception ex) { if (!IsDisposed) status.Text = Lang.T("Mise à jour impossible : {0}", ex.Message); }
        }

        async Task OfferUpdate(Update u)
        {
            using (var f = new AskForm(Lang.T("Mise à jour {0} disponible", u.Version),
                Lang.T("Tu as la version {0}. L'appli va se relancer, tes comptes et tes Roblox ouverts ne sont pas touchés.", Program.Version),
                Lang.T("Mettre à jour"), Lang.T("Plus tard"), Lang.T("Voir les nouveautés"), Updates.Page, false))
                if (f.ShowDialog(this) != DialogResult.OK) return;
            busy = true;
            UpdateUi();
            status.Text = Lang.T("Téléchargement de la version {0}...", u.Version);
            try
            {
                await Updates.Install(u);
                Program.Restart("");
            }
            catch (Exception ex)
            {
                busy = false;
                if (IsDisposed) return;
                UpdateUi();
                status.Text = Lang.T("Mise à jour impossible : {0}", ex.Message);
            }
        }

        void SecurityMenu()
        {
            if (!Store.HasPassword) { AskPassword(PasswordMode.Create, "Mot de passe activé. L'appli se verrouille après {0} minutes sans l'utiliser."); return; }
            var menu = new ContextMenuStrip { ShowImageMargin = false, BackColor = Ui.Row, ForeColor = Ui.Text, Font = Font };
            menu.Items.Add(new ToolStripMenuItem(Lang.T("Verrouiller maintenant"), null, (s, e) => Program.Lock(false)) { ForeColor = Ui.Text });
            menu.Items.Add(new ToolStripMenuItem(Lang.T("Changer le mot de passe"), null, (s, e) => AskPassword(PasswordMode.Change, "Mot de passe changé.")) { ForeColor = Ui.Text });
            menu.Items.Add(new ToolStripMenuItem(Lang.T("Enlever le mot de passe"), null, (s, e) => AskPassword(PasswordMode.Remove, "Mot de passe enlevé.")) { ForeColor = Ui.Text });
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(security, 0, security.Height + Ui.S(4));
        }

        void AskPassword(PasswordMode mode, string done)
        {
            using (var f = new PasswordForm(mode, () => accounts, false))
                if (f.ShowDialog(this) == DialogResult.OK) status.Text = Lang.T(done, LockMinutes);
        }

        void PickLanguage()
        {
            string before = Lang.Code;
            using (var f = new LanguageForm(false))
                if (f.ShowDialog(this) != DialogResult.OK || Lang.Code == before) return;
            Program.Reopen(this);
        }
        
        void EditSettings()
        {
            using (var f = new SettingsForm(RobloxSettings.Load() ?? RobloxSettings.Current()))
            {
                DialogResult answer = f.ShowDialog(this);
                if (answer == DialogResult.Ignore)
                {
                    RobloxSettings.Forget();
                    status.Text = Lang.T("Les prochains Roblox lancés garderont tes réglages habituels.");
                    return;
                }
                if (answer != DialogResult.OK) return;
                f.Result.Save();
                status.Text = Lang.T("Réglages enregistrés pour les prochains Roblox lancés.");
            }
        }

        // ---- Lancement

        async void FollowWindows()
        {
            if (following) return;
            following = true;
            try { await grid.Follow(ScreenArea, () => busy && !IsDisposed); }
            catch (ObjectDisposedException) { /* appli fermee pendant le rangement */ }
            finally { following = false; }
        }

        async Task LaunchRows(List<AccountRow> rows)
        {
            if (busy || rows.Count == 0) return;
            string place = null;
            if (playGame && (!RobloxApi.TryParsePlace(game.Text, out place) || place == null))
            {
                status.Text = Lang.T("Choisis un jeu, ou colle un lien roblox.com/games/... ou un ID.");
                return;
            }
            busy = true;
            UpdateUi();
            int ok = 0;
            string problem = null;
            try
            {
                status.Text = Lang.T("Préparation...");
                await launcher.Prepare();
                FollowWindows();
                foreach (AccountRow row in rows)
                {
                    status.Text = Lang.T("Lancement de {0}...", row.Account.DisplayName);
                    int before = grid.Find().Count;
                    try
                    {
                        try { RobloxSettings.ApplyForLaunch(); }
                        catch (Exception ex) { problem = Lang.T("réglages non appliqués ({0})", ex.Message); }
                        await launcher.Launch(row.Account, place);
                    }
                    catch (Exception ex)
                    {
                        row.SetState(ex.Message);
                        problem = row.Account.DisplayName + " : " + ex.Message;
                        continue;
                    }
                    row.SetState(Lang.T("lancé à {0}", DateTime.Now.ToString("HH:mm")));
                    if (ok++ == 0 && place != null) Remember(place);
                    // Un lancement a la fois : on attend la fenetre avant de passer au suivant.
                    for (int i = 0; i < 90 && row != rows[rows.Count - 1] && grid.Find().Count <= before; i++) await Task.Delay(500);
                }
            }
            catch (Exception ex) { problem = ex.Message; }
            busy = false;
            if (IsDisposed) return;
            status.Text = Lang.T("Lancés : {0} sur {1}.", ok, rows.Count) + (problem == null ? "" : " " + Lang.T("Problème : {0}", problem));
            UpdateUi();
        }
    }
}
