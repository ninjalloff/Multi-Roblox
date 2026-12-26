using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MultiRoblox
{
    // Roblox ne tolere qu'une instance grace a deux objets Windows :
    //  - un mutex : son proprietaire est "le" Roblox actif, les autres attendent leur tour ;
    //  - un evenement : chaque nouveau Roblox le declenche, et le proprietaire du mutex se ferme.
    // Si c'est nous qui possedons le mutex, aucun Roblox n'ecoute l'evenement : ils cohabitent,
    // et en fermer un ne change rien pour les autres.
    static class MutexHolder
    {
        const string RobloxMutex = "ROBLOX_singletonMutex";
        const string SingleName = @"Local\MultiRoblox_Holder";
        public const string HeldName = @"Local\MultiRoblox_Held";
        public const string AppName = "MultiRoblox_App";

        // Processus separe : il reste en vie si on ferme l'appli pendant que des Roblox tournent.
        public static int Run()
        {
            bool first;
            using (new Mutex(true, SingleName, out first))
            {
                if (!first) return 0;
                using (var held = new EventWaitHandle(false, EventResetMode.ManualReset, HeldName))
                using (var roblox = new Mutex(false, RobloxMutex))
                {
                    // Attente bloquante : on est premier dans la file si un Roblox deja ouvert possede le mutex.
                    try { roblox.WaitOne(); }
                    catch (AbandonedMutexException) { /* son proprietaire vient de se fermer : le mutex est a nous */ }
                    held.Set();
                    do Thread.Sleep(1000); while (AppOpen() || RobloxOpen());
                    held.Reset();
                    roblox.ReleaseMutex();
                }
            }
            return 0;
        }

        static bool AppOpen()
        {
            Mutex m;
            if (!Mutex.TryOpenExisting(AppName, out m)) return false;
            m.Dispose();
            return true;
        }

        public static bool RobloxOpen()
        {
            Process[] all = Process.GetProcessesByName("RobloxPlayerBeta");
            foreach (Process p in all) p.Dispose();
            return all.Length > 0;
        }

        public static void Start()
        {
            // Si un gardien tourne deja, le nouveau s'arrete tout seul.
            Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--holder") { UseShellExecute = false }).Dispose();
        }

        public static async Task<bool> IsHeld(int waitMs)
        {
            for (int t = 0; ; t += 100)
            {
                EventWaitHandle e;
                if (EventWaitHandle.TryOpenExisting(HeldName, out e))
                    using (e) if (e.WaitOne(0)) return true;
                if (t >= waitMs) return false;
                await Task.Delay(100);
            }
        }
    }

    class Launcher
    {
        bool detached;

        // Si un Roblox ouvert avant l'appli possede le mutex, il se fermerait au prochain lancement :
        // on lui retire son evenement. Le gardien, deja en file d'attente, prendra le mutex ensuite.
        public async Task Prepare()
        {
            MutexHolder.Start();
            if (await MutexHolder.IsHeld(3000)) { detached = false; return; }
            if (detached) return;
            await Task.Run(() => EventCloser.CloseAll());
            detached = true;
        }
        public async Task Launch(Account a, string placeId)
        {
            string ticket = await RobloxApi.Ticket(a.Cookie);
            Process.Start(new ProcessStartInfo(RobloxApi.LaunchUri(ticket, placeId)) { UseShellExecute = true });
        }
    }
}
