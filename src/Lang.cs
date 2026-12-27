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
            { "Te prévenir des mises à jour ?", new[] { "Notify you about updates?", "¿Avisarte de las actualizaciones?", "Avisar sobre atualizações?", "Über Updates informieren?" } },
            { "À chaque ouverture, l'appli demandera à GitHub s'il existe une nouvelle version. GitHub verra ton adresse IP, comme quand tu visites un site. Rien sur toi ni sur tes comptes n'est envoyé.", new[] { "Each time it opens, the app will ask GitHub if there is a new version. GitHub will see your IP address, like when you visit a website. Nothing about you or your accounts is sent.", "Cada vez que se abra, la app preguntará a GitHub si hay una versión nueva. GitHub verá tu dirección IP, como cuando visitas una web. No se envía nada sobre ti ni sobre tus cuentas.", "Sempre que abrir, o app vai perguntar ao GitHub se há uma versão nova. O GitHub verá seu endereço IP, como quando você visita um site. Nada sobre você ou suas contas é enviado.", "Bei jedem Öffnen fragt die App bei GitHub nach einer neuen Version. GitHub sieht dabei deine IP-Adresse, wie beim Besuch einer Website. Über dich oder deine Konten wird nichts gesendet." } },
            { "Oui, me prévenir", new[] { "Yes, notify me", "Sí, avisarme", "Sim, avisar", "Ja, informieren" } },
            { "Non merci", new[] { "No thanks", "No, gracias", "Não, obrigado", "Nein danke" } },
            { "Mises à jour", new[] { "Updates", "Actualizaciones", "Atualizações", "Updates" } },
            { "Chercher une mise à jour", new[] { "Check for updates", "Buscar actualizaciones", "Procurar atualizações", "Nach Updates suchen" } },
            { "Ne plus me prévenir", new[] { "Stop notifying me", "No avisarme más", "Não avisar mais", "Nicht mehr informieren" } },
            { "Me prévenir à l'ouverture", new[] { "Notify me when the app opens", "Avisarme al abrir la app", "Avisar ao abrir o app", "Beim Öffnen informieren" } },
            { "L'appli ne cherchera plus de mises à jour.", new[] { "The app will no longer check for updates.", "La app ya no buscará actualizaciones.", "O app não vai mais procurar atualizações.", "Die App sucht nicht mehr nach Updates." } },
            { "L'appli cherchera les mises à jour à l'ouverture.", new[] { "The app will check for updates when it opens.", "La app buscará actualizaciones al abrirse.", "O app vai procurar atualizações ao abrir.", "Die App sucht beim Öffnen nach Updates." } },
            { "Recherche d'une mise à jour...", new[] { "Checking for updates...", "Buscando actualizaciones...", "Procurando atualizações...", "Suche nach Updates..." } },
            { "Tu as déjà la dernière version.", new[] { "You already have the latest version.", "Ya tienes la última versión.", "Você já tem a versão mais recente.", "Du hast bereits die neueste Version." } },
            { "Mise à jour impossible : {0}", new[] { "Update failed: {0}", "No se pudo actualizar: {0}", "Não foi possível atualizar: {0}", "Update fehlgeschlagen: {0}" } },
            { "Mise à jour {0} disponible", new[] { "Update {0} available", "Actualización {0} disponible", "Atualização {0} disponível", "Update {0} verfügbar" } },
            { "Tu as la version {0}. L'appli va se relancer, tes comptes et tes Roblox ouverts ne sont pas touchés.", new[] { "You have version {0}. The app will restart; your accounts and open Roblox windows are not affected.", "Tienes la versión {0}. La app se reiniciará; tus cuentas y los Roblox abiertos no se tocan.", "Você tem a versão {0}. O app vai reiniciar; suas contas e os Roblox abertos não são afetados.", "Du hast Version {0}. Die App startet neu; deine Konten und offene Roblox-Fenster bleiben unverändert." } },
            { "Mettre à jour", new[] { "Update", "Actualizar", "Atualizar", "Aktualisieren" } },
            { "Voir les nouveautés", new[] { "See what's new", "Ver las novedades", "Ver as novidades", "Neuigkeiten ansehen" } },
            { "Téléchargement de la version {0}...", new[] { "Downloading version {0}...", "Descargando la versión {0}...", "Baixando a versão {0}...", "Version {0} wird heruntergeladen..." } },
            { "le fichier téléchargé est abîmé", new[] { "the downloaded file is damaged", "el archivo descargado está dañado", "o arquivo baixado está danificado", "die heruntergeladene Datei ist beschädigt" } },
            { "Sécurité", new[] { "Security", "Seguridad", "Segurança", "Sicherheit" } },
            { "Protège tes comptes", new[] { "Protect your accounts", "Protege tus cuentas", "Proteja suas contas", "Schütze deine Konten" } },
            { "Ce mot de passe chiffre tes comptes sur ce PC. L'appli le demandera à chaque ouverture. N'utilise pas ton mot de passe Roblox.", new[] { "This password encrypts your accounts on this PC. The app will ask for it every time it opens. Don't use your Roblox password.", "Esta contraseña cifra tus cuentas en este PC. La app la pedirá cada vez que se abra. No uses tu contraseña de Roblox.", "Esta senha criptografa suas contas neste PC. O app vai pedi-la sempre que abrir. Não use sua senha do Roblox.", "Dieses Passwort verschlüsselt deine Konten auf diesem PC. Die App fragt bei jedem Öffnen danach. Nimm nicht dein Roblox-Passwort." } },
            { "Tes comptes resteront chiffrés par Windows, mais un virus sur ce PC pourra les lire.", new[] { "Your accounts stay encrypted by Windows, but malware on this PC could read them.", "Tus cuentas seguirán cifradas por Windows, pero un virus en este PC podría leerlas.", "Suas contas continuam criptografadas pelo Windows, mas um vírus neste PC poderia lê-las.", "Deine Konten bleiben durch Windows verschlüsselt, aber Schadsoftware auf diesem PC könnte sie lesen." } },
            { "Entre ton mot de passe", new[] { "Enter your password", "Escribe tu contraseña", "Digite sua senha", "Gib dein Passwort ein" } },
            { "Mot de passe", new[] { "Password", "Contraseña", "Senha", "Passwort" } },
            { "Mot de passe actuel", new[] { "Current password", "Contraseña actual", "Senha atual", "Aktuelles Passwort" } },
            { "Nouveau mot de passe ({0} caractères minimum)", new[] { "New password (at least {0} characters)", "Nueva contraseña (mínimo {0} caracteres)", "Nova senha (mínimo de {0} caracteres)", "Neues Passwort (mindestens {0} Zeichen)" } },
            { "Encore une fois", new[] { "Type it again", "Otra vez", "Mais uma vez", "Noch einmal" } },
            { "Si tu l'oublies, personne ne peut le retrouver : il faudra reconnecter tes comptes.", new[] { "If you forget it, nobody can recover it: you'll have to sign in to your accounts again.", "Si la olvidas, nadie puede recuperarla: tendrás que volver a conectar tus cuentas.", "Se você esquecer, ninguém pode recuperá-la: será preciso conectar as contas de novo.", "Wenn du es vergisst, kann es niemand wiederherstellen: Du musst deine Konten neu anmelden." } },
            { "Trop court : {0} caractères minimum.", new[] { "Too short: at least {0} characters.", "Demasiado corta: mínimo {0} caracteres.", "Curta demais: mínimo de {0} caracteres.", "Zu kurz: mindestens {0} Zeichen." } },
            { "Les deux mots de passe sont différents.", new[] { "The two passwords don't match.", "Las dos contraseñas son distintas.", "As duas senhas são diferentes.", "Die beiden Passwörter sind verschieden." } },
            { "Mot de passe incorrect.", new[] { "Wrong password.", "Contraseña incorrecta.", "Senha incorreta.", "Falsches Passwort." } },
            { "Déverrouiller", new[] { "Unlock", "Desbloquear", "Desbloquear", "Entsperren" } },
            { "Mot de passe oublié", new[] { "Forgot password", "Olvidé la contraseña", "Esqueci a senha", "Passwort vergessen" } },
            { "Plus tard", new[] { "Later", "Más tarde", "Mais tarde", "Später" } },
            { "Enlever", new[] { "Remove", "Quitar", "Remover", "Entfernen" } },
            { "Sans le mot de passe, les comptes enregistrés sont illisibles.\nLes effacer de l'appli et repartir de zéro ? Tes comptes Roblox ne sont pas supprimés.", new[] { "Without the password, the saved accounts can't be read.\nErase them from the app and start over? Your Roblox accounts are not deleted.", "Sin la contraseña, las cuentas guardadas no se pueden leer.\n¿Borrarlas de la app y empezar de cero? Tus cuentas de Roblox no se eliminan.", "Sem a senha, as contas salvas não podem ser lidas.\nApagá-las do app e começar do zero? Suas contas do Roblox não são excluídas.", "Ohne das Passwort sind die gespeicherten Konten nicht lesbar.\nAus der App löschen und neu anfangen? Deine Roblox-Konten werden nicht gelöscht." } },
            { "Verrouiller maintenant", new[] { "Lock now", "Bloquear ahora", "Bloquear agora", "Jetzt sperren" } },
            { "Changer le mot de passe", new[] { "Change password", "Cambiar la contraseña", "Mudar a senha", "Passwort ändern" } },
            { "Enlever le mot de passe", new[] { "Remove password", "Quitar la contraseña", "Remover a senha", "Passwort entfernen" } },
            { "Mot de passe activé. L'appli se verrouille après {0} minutes sans l'utiliser.", new[] { "Password on. The app locks after {0} minutes without use.", "Contraseña activada. La app se bloquea tras {0} minutos sin usarla.", "Senha ativada. O app bloqueia após {0} minutos sem uso.", "Passwort aktiv. Die App sperrt sich nach {0} Minuten ohne Nutzung." } },
            { "Mot de passe changé.", new[] { "Password changed.", "Contraseña cambiada.", "Senha alterada.", "Passwort geändert." } },
            { "Mot de passe enlevé.", new[] { "Password removed.", "Contraseña quitada.", "Senha removida.", "Passwort entfernt." } },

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
            { "Mes réglages habituels", new[] { "My usual settings", "Mis ajustes habituales", "Meus ajustes habituais", "Meine Einstellungen" } },
            { "Les prochains Roblox lancés garderont tes réglages habituels.", new[] { "The next Roblox you launch will keep your usual settings.", "Los próximos Roblox que abras mantendrán tus ajustes habituales.", "Os próximos Roblox que você abrir vão manter seus ajustes habituais.", "Die nächsten Roblox-Starts behalten deine üblichen Einstellungen." } },
            { "Seulement pour les Roblox lancés depuis l'appli, sur tous les comptes. Le Roblox que tu ouvres normalement garde tes réglages habituels.", new[] { "Only for Roblox launched from the app, on all accounts. Roblox opened the normal way keeps your usual settings.", "Solo para los Roblox abiertos desde la app, en todas las cuentas. El Roblox que abres normalmente mantiene tus ajustes habituales.", "Só para os Roblox abertos pelo app, em todas as contas. O Roblox que você abre normalmente mantém seus ajustes habituais.", "Nur für Roblox-Starts über die App, bei allen Konten. Normal geöffnetes Roblox behält deine üblichen Einstellungen." } },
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
            var logo = new PictureBox { Left = (width - Ui.S(56)) / 2, Top = y, Width = Ui.S(56), Height = Ui.S(56), Image = Ui.Logo(56) };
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
