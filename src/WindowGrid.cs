using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MultiRoblox
{
    // Range les fenetres Roblox en mosaique, facon ecran de cameras de surveillance.
    class WindowGrid
    {
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);

        // NOSENDCHANGING : Roblox ne peut pas imposer sa taille minimale. ASYNC : une fenetre figee ne bloque pas l'appli.
        const uint NoActivate = 0x10, NoSendChanging = 0x400, Async = 0x4000, NoMoveSize = 0x3;
        static readonly IntPtr TopMost = new IntPtr(-1), NotTopMost = new IntPtr(-2);

        List<IntPtr> order = new List<IntPtr>();

        // Fenetres dans leur ordre d'arrivee, pour que chacune garde sa place.
        public List<IntPtr> Find()
        {
            var pids = new HashSet<uint>();
            foreach (Process p in Process.GetProcessesByName("RobloxPlayerBeta")) { pids.Add((uint)p.Id); p.Dispose(); }
            var found = new List<IntPtr>();
            if (pids.Count > 0)
                EnumWindows((h, l) =>
                {
                    uint pid;
                    GetWindowThreadProcessId(h, out pid);
                    RECT r;
                    if (pids.Contains(pid) && IsWindowVisible(h) && GetWindow(h, 4) == IntPtr.Zero && GetWindowTextLength(h) > 0
                        && GetWindowRect(h, out r) && (IsIconic(h) || (r.R - r.L > 100 && r.B - r.T > 100)))
                        found.Add(h);
                    return true;
                }, IntPtr.Zero);
            order = order.Where(found.Contains).Concat(found.Where(h => !order.Contains(h))).ToList();
            return order.ToList();
        }

        public static Rectangle[] Cells(Rectangle area, int n)
        {
            var cells = new Rectangle[n];
            int cols = (int)Math.Ceiling(Math.Sqrt(n));
            int rows = n == 0 ? 0 : (n + cols - 1) / cols;
            for (int i = 0; i < n; i++)
            {
                int row = i / cols, col = i % cols;
                int inRow = row == rows - 1 ? n - row * cols : cols; // la derniere ligne occupe toute la largeur
                int x1 = area.Left + area.Width * col / inRow, x2 = area.Left + area.Width * (col + 1) / inRow;
                int y1 = area.Top + area.Height * row / rows, y2 = area.Top + area.Height * (row + 1) / rows;
                cells[i] = Rectangle.FromLTRB(x1, y1, x2, y2);
            }
            return cells;
        }

        public int Arrange(Rectangle area)
        {
            List<IntPtr> windows = Find();
            Rectangle[] cells = Cells(area, windows.Count);
            for (int i = 0; i < windows.Count; i++) { Place(windows[i], cells[i]); Raise(windows[i]); }
            return windows.Count;
        }

        static void Place(IntPtr h, Rectangle target)
        {
            if (IsIconic(h) || IsZoomed(h)) ShowWindowAsync(h, 9);
            // Windows ajoute des bords invisibles : on les compense pour que les fenetres se touchent.
            RECT w, f;
            int l = 0, t = 0, r = 0, b = 0;
            if (!IsIconic(h) && GetWindowRect(h, out w) && DwmGetWindowAttribute(h, 9, out f, 16) == 0)
            {
                l = Margin(f.L - w.L); t = Margin(f.T - w.T); r = Margin(w.R - f.R); b = Margin(w.B - f.B);
            }
            SetWindowPos(h, IntPtr.Zero, target.X - l, target.Y - t, target.Width + l + r, target.Height + t + b, 0x4 | NoActivate | NoSendChanging | Async);
        }

        static int Margin(int v) { return v < 0 || v > 30 ? 0 : v; }

        // Passe devant tout le reste sans rester bloquee "toujours visible".
        static void Raise(IntPtr h)
        {
            SetWindowPos(h, TopMost, 0, 0, 0, 0, NoMoveSize | NoActivate | Async);
            SetWindowPos(h, NotTopMost, 0, 0, 0, 0, NoMoveSize | NoActivate | Async);
        }

        static bool InPlace(IntPtr h, Rectangle c)
        {
            RECT f;
            if (IsIconic(h) || IsZoomed(h) || DwmGetWindowAttribute(h, 9, out f, 16) != 0) return false;
            return Math.Abs(f.L - c.Left) <= 3 && Math.Abs(f.T - c.Top) <= 3 && Math.Abs(f.R - c.Right) <= 3 && Math.Abs(f.B - c.Bottom) <= 3;
        }

        // Range tout a chaque nouvelle fenetre, puis corrige pendant quelques secondes car Roblox
        // replace sa fenetre en demarrant. Ensuite on n'y touche plus : l'utilisateur en fait ce qu'il veut.
        public async Task Follow(Func<Rectangle> area, Func<bool> launching)
        {
            var known = new HashSet<IntPtr>(Find());
            DateTime settle = DateTime.MinValue, giveUp = DateTime.UtcNow.AddSeconds(40);
            while (true)
            {
                if (launching()) giveUp = DateTime.UtcNow.AddSeconds(40);
                List<IntPtr> now = Find();
                if (now.Any(h => !known.Contains(h)))
                {
                    known.UnionWith(now);
                    Arrange(area());
                    settle = DateTime.UtcNow.AddSeconds(10);
                }
                else if (DateTime.UtcNow < settle && Control.MouseButtons == MouseButtons.None)
                {
                    Rectangle[] cells = Cells(area(), now.Count);
                    for (int i = 0; i < now.Count; i++)
                        if (!InPlace(now[i], cells[i])) Place(now[i], cells[i]);
                }
                if (!launching() && DateTime.UtcNow > settle && (settle != DateTime.MinValue || DateTime.UtcNow > giveUp)) return;
                await Task.Delay(600);
            }
        }

        // Roblox lit ce reglage au demarrage : sans ca il s'ouvre en plein ecran par-dessus les autres.
        public static void ForceWindowed()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox");
            if (!Directory.Exists(dir)) return;
            foreach (string file in Directory.GetFiles(dir, "GlobalBasicSettings_*.xml").Where(f => !f.EndsWith("_Studio.xml")))
            {
                try { WindowedFile(file); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public static void WindowedFile(string file)
        {
            string xml = File.ReadAllText(file);
            string changed = xml.Replace("<bool name=\"Fullscreen\">true</bool>", "<bool name=\"Fullscreen\">false</bool>")
                                .Replace("<bool name=\"StartMaximized\">true</bool>", "<bool name=\"StartMaximized\">false</bool>");
            if (changed != xml) File.WriteAllText(file, changed, new UTF8Encoding(false));
        }
    }
}
