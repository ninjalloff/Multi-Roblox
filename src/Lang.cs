using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace MultiRoblox
{
    // Textes de l'appli. Le francais sert de cle ; pour ajouter une langue, ajoute une colonne partout.
    static class Lang
    {
        public static readonly string[] Codes = { "fr", "en", "es", "pt", "de" };
        public static readonly string[] Names = { "Français", "English", "Español", "Português", "Deutsch" };
        static readonly string[] Locales = { "fr-FR", "en-US", "es-ES", "pt-BR", "de-DE" };
        static readonly string FilePath = Path.Combine(Program.DataDir, "langue.txt");
        static int current;

        public static string Code { get { return Codes[current]; } }
        public static string Locale { get { return Locales[current]; } }                                     // fr-FR
        public static string RobloxLocale { get { return Locale.ToLowerInvariant().Replace('-', '_'); } }    // fr_fr

        // Vrai si une langue a deja ete choisie. Sinon, on propose celle de Windows (ou l'anglais).
        public static bool Load()
        {
            string saved = null;
            try { if (File.Exists(FilePath)) saved = File.ReadAllText(FilePath).Trim(); }
            catch (IOException) { }
            int i = Array.IndexOf(Codes, saved);
            if (i >= 0) { current = i; return true; }
            i = Array.IndexOf(Codes, CultureInfo.InstalledUICulture.TwoLetterISOLanguageName);
            current = i >= 0 ? i : 1;
            return false;
        }

        public static void Set(string code) { current = Array.IndexOf(Codes, code); }
        public static void Save() { File.WriteAllText(FilePath, Code); }

        public static string T(string french, params object[] args)
        {
            string[] t;
            string s = current > 0 && Texts.TryGetValue(french, out t) ? t[current - 1] : french;
            return args.Length == 0 ? s : string.Format(s, args);
        }

        // Dans l'ordre de Codes, sans le francais : anglais, espagnol, portugais, allemand.
        public static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            { "Choisis ta langue", new[] { "Choose your language", "Elige tu idioma", "Escolha seu idioma", "Wähle deine Sprache" } },
            { "Tu pourras la changer en haut de l'appli.", new[] { "You can change it at the top of the app.", "Puedes cambiarlo arriba en la app.", "Você pode mudar no topo do app.", "Du kannst sie oben in der App ändern." } },
            { "Langue", new[] { "Language", "Idioma", "Idioma", "Sprache" } },
            { "Ferme d'abord l'autre fenêtre Multi-Roblox, puis relance.", new[] { "Close the other Multi-Roblox window first, then try again.", "Cierra primero la otra ventana de Multi-Roblox y vuelve a abrirlo.", "Feche primeiro a outra janela do Multi-Roblox e abra de novo.", "Schließe zuerst das andere Multi-Roblox-Fenster und starte dann neu." } },

            { "session expirée, reconnecte ce compte avec « Ajouter un compte »", new[] { "session expired, sign in again with \"Add account\"", "sesión caducada, vuelve a conectar la cuenta con «Añadir cuenta»", "sessão expirada, conecte de novo com \"Adicionar conta\"", "Sitzung abgelaufen, melde dich über „Konto hinzufügen“ neu an" } },
            { "Roblox a refusé le lancement (code {0})", new[] { "Roblox refused the launch (code {0})", "Roblox rechazó el inicio (código {0})", "O Roblox recusou a abertura (código {0})", "Roblox hat den Start abgelehnt (Code {0})" } },
            { "Roblox a refusé le lancement", new[] { "Roblox refused the launch", "Roblox rechazó el inicio", "O Roblox recusou a abertura", "Roblox hat den Start abgelehnt" } },
            { "Connexion à Roblox", new[] { "Sign in to Roblox", "Iniciar sesión en Roblox", "Entrar no Roblox", "Bei Roblox anmelden" } },
            { "La page de connexion ne s'ouvre pas : {0}", new[] { "The sign-in page won't open: {0}", "La página de inicio de sesión no se abre: {0}", "A página de login não abre: {0}", "Die Anmeldeseite lässt sich nicht öffnen: {0}" } },

            { "Sélectionner {0}", new[] { "Select {0}", "Seleccionar {0}", "Selecionar {0}", "{0} auswählen" } },
            { "Lancer", new[] { "Launch", "Abrir", "Abrir", "Starten" } },
            { "Retirer", new[] { "Remove", "Quitar", "Remover", "Entfernen" } },
            { "+ Ajouter un compte", new[] { "+ Add account", "+ Añadir cuenta", "+ Adicionar conta", "+ Konto hinzufügen" } },
            { "Accueil Roblox", new[] { "Roblox home", "Inicio de Roblox", "Início do Roblox", "Roblox-Startseite" } },
            { "Un jeu", new[] { "A game", "Un juego", "Um jogo", "Ein Spiel" } },
            { "Réglages Roblox", new[] { "Roblox settings", "Ajustes de Roblox", "Ajustes do Roblox", "Roblox-Einstellungen" } },
            { "Lien ou ID du jeu", new[] { "Game link or ID", "Enlace o ID del juego", "Link ou ID do jogo", "Spiel-Link oder ID" } },
            { "Récents", new[] { "Recent", "Recientes", "Recentes", "Zuletzt" } },
            { "Favoris", new[] { "Favorites", "Favoritos", "Favoritos", "Favoriten" } },
            { "Favoris de {0}", new[] { "{0}'s favorites", "Favoritos de {0}", "Favoritos de {0}", "Favoriten von {0}" } },
            { "Lancer la sélection", new[] { "Launch selected", "Abrir selección", "Abrir seleção", "Auswahl starten" } },
            { "Tout lancer", new[] { "Launch all", "Abrir todo", "Abrir tudo", "Alle starten" } },
            { "Ranger les fenêtres", new[] { "Arrange windows", "Ordenar ventanas", "Organizar janelas", "Fenster anordnen" } },
            { "Aucun compte pour l'instant.\nClique sur « + Ajouter un compte » pour te connecter.", new[] { "No accounts yet.\nClick \"+ Add account\" to sign in.", "Todavía no hay cuentas.\nHaz clic en «+ Añadir cuenta» para iniciar sesión.", "Nenhuma conta ainda.\nClique em \"+ Adicionar conta\" para entrar.", "Noch keine Konten.\nKlicke auf „+ Konto hinzufügen“, um dich anzumelden." } },
            { "Aucune fenêtre Roblox ouverte.", new[] { "No Roblox window is open.", "No hay ninguna ventana de Roblox abierta.", "Nenhuma janela do Roblox aberta.", "Kein Roblox-Fenster geöffnet." } },
            { "Impossible de lire les comptes enregistrés : {0}", new[] { "Can't read the saved accounts: {0}", "No se pueden leer las cuentas guardadas: {0}", "Não foi possível ler as contas salvas: {0}", "Gespeicherte Konten können nicht gelesen werden: {0}" } },
            { "Les jeux que tu lances d'ici apparaîtront ici.", new[] { "Games you launch from here will show up here.", "Aquí aparecerán los juegos que abras desde la app.", "Os jogos que você abrir por aqui vão aparecer aqui.", "Hier erscheinen die Spiele, die du von hier startest." } },
            { "Ajoute d'abord un compte", new[] { "Add an account first", "Añade primero una cuenta", "Adicione uma conta primeiro", "Füge zuerst ein Konto hinzu" } },
            { "Chargement...", new[] { "Loading...", "Cargando...", "Carregando...", "Wird geladen..." } },
            { "Aucun favori sur ce compte.", new[] { "No favorites on this account.", "Esta cuenta no tiene favoritos.", "Nenhum favorito nesta conta.", "Keine Favoriten in diesem Konto." } },
            { "Favoris indisponibles : {0}", new[] { "Favorites unavailable: {0}", "Favoritos no disponibles: {0}", "Favoritos indisponíveis: {0}", "Favoriten nicht verfügbar: {0}" } },
            { "Jeu {0}", new[] { "Game {0}", "Juego {0}", "Jogo {0}", "Spiel {0}" } },
            { "{0} ajouté.", new[] { "{0} added.", "Cuenta añadida: {0}.", "Conta adicionada: {0}.", "{0} hinzugefügt." } },
            { "{0} reconnecté.", new[] { "{0} signed in again.", "Cuenta reconectada: {0}.", "Conta reconectada: {0}.", "{0} neu angemeldet." } },
            { "Retirer {0} de la liste ?\nLe compte Roblox n'est pas supprimé.", new[] { "Remove {0} from the list?\nThe Roblox account is not deleted.", "¿Quitar {0} de la lista?\nLa cuenta de Roblox no se elimina.", "Remover {0} da lista?\nA conta do Roblox não é excluída.", "{0} aus der Liste entfernen?\nDas Roblox-Konto wird nicht gelöscht." } },
            { "Réglages enregistrés pour les prochains Roblox lancés.", new[] { "Settings saved for the next Roblox you launch.", "Ajustes guardados para los próximos Roblox que abras.", "Ajustes salvos para os próximos Roblox que você abrir.", "Einstellungen für die nächsten Roblox-Starts gespeichert." } },
            { "Choisis un jeu, ou colle un lien roblox.com/games/... ou un ID.", new[] { "Pick a game, or paste a roblox.com/games/... link or an ID.", "Elige un juego, o pega un enlace roblox.com/games/... o un ID.", "Escolha um jogo, ou cole um link roblox.com/games/... ou um ID.", "Wähle ein Spiel oder füge einen Link roblox.com/games/... oder eine ID ein." } },
            { "Préparation...", new[] { "Getting ready...", "Preparando...", "Preparando...", "Wird vorbereitet..." } },
            { "Lancement de {0}...", new[] { "Launching {0}...", "Abriendo {0}...", "Abrindo {0}...", "{0} wird gestartet..." } },
            { "réglages non appliqués ({0})", new[] { "settings not applied ({0})", "ajustes no aplicados ({0})", "ajustes não aplicados ({0})", "Einstellungen nicht übernommen ({0})" } },
            { "lancé à {0}", new[] { "launched at {0}", "abierto a las {0}", "aberto às {0}", "gestartet um {0}" } },
            { "Lancés : {0} sur {1}.", new[] { "Launched: {0} of {1}.", "Abiertos: {0} de {1}.", "Abertos: {0} de {1}.", "Gestartet: {0} von {1}." } },
            { "Problème : {0}", new[] { "Problem: {0}", "Problema: {0}", "Problema: {0}", "Problem: {0}" } },

            { "FPS max", new[] { "Max FPS", "FPS máx.", "FPS máx.", "Max. FPS" } },
            { "Qualité graphique", new[] { "Graphics quality", "Calidad gráfica", "Qualidade gráfica", "Grafikqualität" } },
            { "Sensibilité souris", new[] { "Mouse sensitivity", "Sensibilidad del ratón", "Sensibilidade do mouse", "Mausempfindlichkeit" } },
            { "Volume", new[] { "Volume", "Volumen", "Volume", "Lautstärke" } },
            { "Textures au minimum (moins de RAM)", new[] { "Lowest textures (uses less RAM)", "Texturas al mínimo (menos RAM)", "Texturas no mínimo (menos RAM)", "Niedrigste Texturen (weniger RAM)" } },
            { "Mode éco", new[] { "Eco mode", "Modo eco", "Modo eco", "Eco-Modus" } },
            { "Mes réglages d'avant", new[] { "My previous settings", "Mis ajustes de antes", "Meus ajustes de antes", "Vorherige Einstellungen" } },
            { "S'applique à tous les comptes, au prochain Roblox lancé depuis l'appli. Ce que tu changes en jeu sera remplacé par ces réglages.", new[] { "Applies to all accounts, the next time you launch Roblox from the app. Changes you make in game will be replaced by these settings.", "Se aplica a todas las cuentas la próxima vez que abras Roblox desde la app. Lo que cambies en el juego se reemplazará por estos ajustes.", "Vale para todas as contas na próxima vez que você abrir o Roblox pelo app. O que você mudar no jogo será substituído por estes ajustes.", "Gilt für alle Konten beim nächsten Roblox-Start über die App. Änderungen im Spiel werden durch diese Einstellungen ersetzt." } },
            { "Enregistrer", new[] { "Save", "Guardar", "Salvar", "Speichern" } },
            { "Annuler", new[] { "Cancel", "Cancelar", "Cancelar", "Abbrechen" } }
        };
    }

    // Affiche au premier lancement, puis depuis le bouton en haut de l'appli.
    class LanguageForm : Form
    {
        public LanguageForm(bool firstRun)
        {
            Text = "Multi-Roblox";
            BackColor = Ui.Back;
            ForeColor = Ui.Text;
            Font = Ui.F(9.5f);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = firstRun;
            StartPosition = firstRun ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            Ui.DarkTitle(this);

            int width = Ui.S(360), y = Ui.S(24);
            var logo = new PictureBox { Left = (width - Ui.S(56)) / 2, Top = y, Width = Ui.S(56), Height = Ui.S(56), SizeMode = PictureBoxSizeMode.Zoom, Image = Image.FromStream(new MemoryStream(Program.Resource("logo.png"))) };
            y += Ui.S(68);
            var title = new Label { Text = Lang.T("Choisis ta langue"), Top = y, Width = width, Height = Ui.S(34), TextAlign = ContentAlignment.MiddleCenter, Font = Ui.F(14, FontStyle.Bold) };
            y += Ui.S(46);
            Controls.AddRange(new Control[] { logo, title });

            for (int i = 0; i < Lang.Codes.Length; i++)
            {
                string code = Lang.Codes[i];
                var b = new RoundButton(Lang.Names[i], 280, code == Lang.Code ? Ui.Accent : Ui.Btn) { Left = Ui.S(40), Top = y };
                b.Click += (s, e) => { Lang.Set(code); Lang.Save(); DialogResult = DialogResult.OK; };
                Controls.Add(b);
                if (code == Lang.Code) ActiveControl = b;
                y += Ui.S(44);
            }

            if (firstRun)
            {
                Controls.Add(new Label { Text = Lang.T("Tu pourras la changer en haut de l'appli."), Top = y + Ui.S(4), Width = width, Height = Ui.S(22), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Ui.Dim, Font = Ui.F(9) });
                y += Ui.S(30);
            }
            ClientSize = new Size(width, y + Ui.S(16));
        }

        protected override bool ProcessDialogKey(Keys k)
        {
            if (k == Keys.Escape) { Close(); return true; }
            return base.ProcessDialogKey(k);
        }
    }
}
