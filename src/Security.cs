using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MultiRoblox
{
    // Comptes enregistres. Toujours chiffres par Windows (DPAPI) : lisibles seulement par cette session Windows, sur ce PC.
    // Avec un mot de passe, ils sont d'abord chiffres avec une cle tiree de ce mot de passe, que l'appli n'enregistre nulle part :
    // copier le fichier, ou meme faire tourner un programme dans la session Windows, ne suffit plus pour le lire.
    static class Store
    {
        const int Iterations = 600000;                          // PBKDF2-SHA256 : ralentit les essais de mots de passe
        static readonly byte[] Magic = Encoding.ASCII.GetBytes("MRP1");
        static readonly string FilePath = Path.Combine(Program.DataDir, "accounts.dat");
        static byte[] key, salt;

        public static bool HasPassword { get { return key != null; } }

        // Vrai si le fichier demande un mot de passe qui n'a pas encore ete donne.
        public static bool Locked
        {
            get
            {
                if (key != null || !File.Exists(FilePath)) return false;
                try { return IsProtected(ReadFile()); }
                catch (CryptographicException) { return false; /* fichier illisible : la fenetre principale l'explique */ }
            }
        }

        static byte[] ReadFile() { return ProtectedData.Unprotect(File.ReadAllBytes(FilePath), null, DataProtectionScope.CurrentUser); }
        static bool IsProtected(byte[] b) { return b.Length > 68 && b.Take(4).SequenceEqual(Magic); }

        public static bool Unlock(string password)
        {
            byte[] b = ReadFile();
            byte[] s = Part(b, 4, 16), k = Derive(password, s);
            if (Open(b, k) == null) return false;
            key = k; salt = s;
            return true;
        }

        public static bool Check(string password)
        {
            return key != null && Same(Derive(password, salt), key);
        }

        // null = plus de mot de passe.
        public static void SetPassword(string password, List<Account> accounts)
        {
            byte[] oldKey = key, oldSalt = salt;
            if (password == null) { key = salt = null; }
            else { byte[] s = Random(16); key = Derive(password, s); salt = s; }
            try { Save(accounts); }
            catch { key = oldKey; salt = oldSalt; throw; }
        }

        public static void Forget() { File.Delete(FilePath); key = salt = null; }

        public static List<Account> Load()
        {
            if (!File.Exists(FilePath)) return new List<Account>();
            byte[] plain = ReadFile();
            if (IsProtected(plain))
            {
                plain = key == null ? null : Open(plain, key);
                if (plain == null) throw new CryptographicException("MRP1");
            }
            return new JavaScriptSerializer().Deserialize<List<Account>>(Encoding.UTF8.GetString(plain));
        }

        public static void Save(List<Account> accounts)
        {
            byte[] plain = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(accounts));
            if (key != null) plain = Seal(plain);
            string tmp = FilePath + ".tmp";
            File.WriteAllBytes(tmp, ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
            else File.Move(tmp, FilePath);
        }

        // Format : "MRP1", sel (16), vecteur (16), HMAC-SHA256 (32), AES-256-CBC.
        static byte[] Seal(byte[] plain)
        {
            byte[] iv = Random(16), body;
            using (Aes aes = NewAes(key, iv))
            using (ICryptoTransform t = aes.CreateEncryptor()) body = t.TransformFinalBlock(plain, 0, plain.Length);
            return Join(Magic, salt, iv, Mac(key, Join(Magic, salt, iv, body)), body);
        }

        // null si le mot de passe est faux ou si le fichier a ete modifie.
        static byte[] Open(byte[] b, byte[] k)
        {
            byte[] iv = Part(b, 20, 16), body = Part(b, 68, b.Length - 68);
            if (!Same(Mac(k, Join(Part(b, 0, 36), body)), Part(b, 36, 32))) return null;
            using (Aes aes = NewAes(k, iv))
            using (ICryptoTransform t = aes.CreateDecryptor()) return t.TransformFinalBlock(body, 0, body.Length);
        }

        static Aes NewAes(byte[] k, byte[] iv)
        {
            Aes aes = new AesCng { KeySize = 256, Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 };
            aes.Key = SubKey(k, "chiffrement");
            aes.IV = iv;
            return aes;
        }

        static byte[] Mac(byte[] k, byte[] data) { using (var h = new HMACSHA256(SubKey(k, "controle"))) return h.ComputeHash(data); }
        static byte[] SubKey(byte[] k, string use) { using (var h = new HMACSHA256(k)) return h.ComputeHash(Encoding.ASCII.GetBytes(use)); }

        static byte[] Derive(string password, byte[] s)
        {
            using (var d = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(password.Normalize()), s, Iterations, HashAlgorithmName.SHA256)) return d.GetBytes(32);
        }

        static byte[] Random(int n) { var b = new byte[n]; using (var r = new RNGCryptoServiceProvider()) r.GetBytes(b); return b; }
        static byte[] Part(byte[] b, int start, int n) { var r = new byte[n]; Buffer.BlockCopy(b, start, r, 0, n); return r; }
        static byte[] Join(params byte[][] parts) { return parts.SelectMany(p => p).ToArray(); }

        static bool Same(byte[] a, byte[] b)
        {
            int diff = a.Length ^ b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }

    enum PasswordMode { Create, Unlock, Change, Remove }

    class PasswordForm : Form
    {
        const int MinLength = 8;
        readonly PasswordMode mode;
        readonly Func<List<Account>> accounts;
        readonly TextBox current, first, second;
        readonly Label error;
        readonly RoundButton ok;
        int y;

        // offered : propose au demarrage, donc "Plus tard" au lieu de "Annuler".
        public PasswordForm(PasswordMode mode, Func<List<Account>> accounts, bool offered)
        {
            this.mode = mode;
            this.accounts = accounts;
            bool alone = offered || mode == PasswordMode.Unlock;
            Text = "Multi-Roblox";
            BackColor = Ui.Back;
            ForeColor = Ui.Text;
            Font = Ui.F(9.5f);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = ShowInTaskbar = alone;
            StartPosition = alone ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            Ui.DarkTitle(this);

            int width = Ui.S(400);
            y = Ui.S(20);
            string title = mode == PasswordMode.Unlock ? "Entre ton mot de passe" : mode == PasswordMode.Create ? "Protège tes comptes"
                : mode == PasswordMode.Change ? "Changer le mot de passe" : "Enlever le mot de passe";
            AddText(Lang.T(title), Ui.F(14, FontStyle.Bold), Ui.Text, width);
            if (mode == PasswordMode.Create)
                AddText(Lang.T("Ce mot de passe chiffre tes comptes sur ce PC. L'appli le demandera à chaque ouverture. N'utilise pas ton mot de passe Roblox."), Ui.F(9), Ui.Dim, width);
            if (mode == PasswordMode.Remove)
                AddText(Lang.T("Tes comptes resteront chiffrés par Windows, mais un virus sur ce PC pourra les lire."), Ui.F(9), Ui.Dim, width);

            if (mode != PasswordMode.Create) current = AddBox(Lang.T(mode == PasswordMode.Unlock ? "Mot de passe" : "Mot de passe actuel"), width);
            if (mode == PasswordMode.Create || mode == PasswordMode.Change)
            {
                first = AddBox(Lang.T("Nouveau mot de passe ({0} caractères minimum)", MinLength), width);
                second = AddBox(Lang.T("Encore une fois"), width);
            }
            if (mode == PasswordMode.Create || mode == PasswordMode.Change)
                AddText(Lang.T("Si tu l'oublies, personne ne peut le retrouver : il faudra reconnecter tes comptes."), Ui.F(9), Ui.Dim, width);

            error = new Label { Left = Ui.S(20), Top = y, Width = width - Ui.S(40), Height = Ui.S(22), ForeColor = Color.FromArgb(255, 120, 120), AutoEllipsis = true };
            y += Ui.S(30);
            ok = new RoundButton(Lang.T(mode == PasswordMode.Unlock ? "Déverrouiller" : mode == PasswordMode.Remove ? "Enlever" : "Enregistrer"), 130, Ui.Accent) { Top = y };
            ok.Left = width - ok.Width - Ui.S(20);
            var other = new RoundButton(Lang.T(mode == PasswordMode.Unlock ? "Mot de passe oublié" : offered ? "Plus tard" : "Annuler"), 100, Ui.Btn) { Top = y };
            other.Left = mode == PasswordMode.Unlock ? Ui.S(20) : ok.Left - other.Width - Ui.S(8);
            Controls.AddRange(new Control[] { error, ok, other });
            ClientSize = new Size(width, y + Ui.S(52));
            AcceptButton = ok;
            ok.Click += async (s, e) => await Submit();
            other.Click += (s, e) => { if (mode == PasswordMode.Unlock) Forgot(); else Close(); };
        }

        void AddText(string text, Font font, Color color, int width)
        {
            var l = new Label { Text = text, Left = Ui.S(20), Top = y, MaximumSize = new Size(width - Ui.S(40), 0), AutoSize = true, Font = font, ForeColor = color };
            Controls.Add(l);
            y += l.PreferredHeight + Ui.S(12);
        }

        TextBox AddBox(string label, int width)
        {
            Controls.Add(new Label { Text = label, Left = Ui.S(20), Top = y, AutoSize = true });
            y += Ui.S(22);
            var panel = new RoundPanel { Left = Ui.S(20), Top = y, Width = width - Ui.S(40), Height = Ui.S(38), Cursor = Cursors.IBeam };
            var box = new TextBox { Left = Ui.S(12), Top = Ui.S(9), Width = panel.Width - Ui.S(24), BorderStyle = BorderStyle.None, BackColor = Ui.Row, ForeColor = Ui.Text, Font = Ui.F(10), UseSystemPasswordChar = true, AccessibleName = label };
            panel.Click += (s, e) => box.Focus();
            box.TextChanged += (s, e) => error.Text = "";
            panel.Controls.Add(box);
            Controls.Add(panel);
            y += Ui.S(50);
            return box;
        }

        async Task Submit()
        {
            if (first != null && first.Text.Length < MinLength) { Fail(first, Lang.T("Trop court : {0} caractères minimum.", MinLength)); return; }
            if (first != null && first.Text != second.Text) { Fail(second, Lang.T("Les deux mots de passe sont différents.")); return; }
            string old = current == null ? null : current.Text, fresh = first == null ? null : first.Text;
            Enabled = false; // le calcul de la cle prend un instant, expres
            UseWaitCursor = true;
            bool good = false;
            string problem = Lang.T("Mot de passe incorrect.");
            try
            {
                good = await Task.Run(() =>
                {
                    if (mode == PasswordMode.Unlock) return Store.Unlock(old);
                    if (mode != PasswordMode.Create && !Store.Check(old)) return false;
                    Store.SetPassword(fresh, accounts());
                    return true;
                });
            }
            catch (Exception ex) { problem = ex.Message; }
            UseWaitCursor = false;
            Enabled = true;
            if (good) DialogResult = DialogResult.OK;
            else Fail(current ?? first, problem);
        }

        void Fail(TextBox box, string message)
        {
            error.Text = message;
            box.Focus();
            box.SelectAll();
        }

        void Forgot()
        {
            string question = Lang.T("Sans le mot de passe, les comptes enregistrés sont illisibles.\nLes effacer de l'appli et repartir de zéro ? Tes comptes Roblox ne sont pas supprimés.");
            if (MessageBox.Show(this, question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            Store.Forget();
            DialogResult = DialogResult.OK;
        }

        protected override bool ProcessDialogKey(Keys k)
        {
            if (k == Keys.Escape && mode != PasswordMode.Unlock) { Close(); return true; }
            return base.ProcessDialogKey(k);
        }
    }
}
