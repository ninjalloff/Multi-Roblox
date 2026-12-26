using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MultiRoblox
{
    // Ferme le handle ROBLOX_singletonEvent d'un Roblox ouvert avant l'appli,
    // comme "Close Handle" dans Process Explorer. Rien d'autre n'est lu ni modifie dans Roblox.
    static class EventCloser
    {
        const string Target = @"\ROBLOX_singletonEvent";

        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DuplicateHandle(IntPtr fromProcess, IntPtr from, IntPtr toProcess, out IntPtr to, uint access, bool inherit, uint options);
        [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr process, int info, IntPtr buffer, int size, out int needed);
        [DllImport("ntdll.dll")] static extern int NtQueryObject(IntPtr h, int info, IntPtr buffer, int size, out int needed);

        // Renvoie le nombre de handles fermes. Leve une exception si Windows refuse l'acces.
        public static int CloseAll()
        {
            int closed = 0;
            foreach (Process p in Process.GetProcessesByName("RobloxPlayerBeta"))
                using (p) closed += CloseIn(p.Id);
            return closed;
        }

        internal static int CloseIn(int pid)
        {
            IntPtr process = OpenProcess(0x0440, false, pid); // DUP_HANDLE | QUERY_INFORMATION
            if (process == IntPtr.Zero) throw new Win32Exception();
            int closed = 0;
            IntPtr buffer = IntPtr.Zero;
            try
            {
                int size = 1 << 16, status;
                while (true)
                {
                    buffer = Marshal.AllocHGlobal(size);
                    int needed;
                    status = NtQueryInformationProcess(process, 51, buffer, size, out needed); // ProcessHandleInformation
                    if (status != unchecked((int)0xC0000004)) break;
                    Marshal.FreeHGlobal(buffer);
                    buffer = IntPtr.Zero;
                    size = Math.Max(size * 2, needed + 4096);
                }
                if (status != 0) throw new Exception("NtQueryInformationProcess 0x" + status.ToString("X8"));
                long count = Marshal.ReadInt64(buffer);
                for (long i = 0; i < count; i++)
                {
                    IntPtr remote = Marshal.ReadIntPtr(new IntPtr(buffer.ToInt64() + 16 + i * 40));
                    IntPtr copy;
                    if (!DuplicateHandle(process, remote, GetCurrentProcess(), out copy, 0, false, 2)) continue; // memes droits
                    bool match;
                    // Le type d'abord : demander le nom d'un handle de pipe peut bloquer.
                    try { match = Query(copy, 2) == "Event" && (Query(copy, 1) ?? "").EndsWith(Target, StringComparison.Ordinal); }
                    finally { CloseHandle(copy); }
                    if (!match) continue;
                    if (!DuplicateHandle(process, remote, GetCurrentProcess(), out copy, 0, false, 3)) throw new Win32Exception(); // ferme la source
                    CloseHandle(copy);
                    closed++;
                }
                return closed;
            }
            finally
            {
                if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
                CloseHandle(process);
            }
        }

        // Les deux structures commencent par une UNICODE_STRING.
        static string Query(IntPtr h, int info)
        {
            const int Size = 4096;
            IntPtr b = Marshal.AllocHGlobal(Size);
            try
            {
                int needed;
                if (NtQueryObject(h, info, b, Size, out needed) != 0) return null;
                int bytes = Marshal.ReadInt16(b);
                IntPtr text = Marshal.ReadIntPtr(b, 8);
                return text == IntPtr.Zero ? null : Marshal.PtrToStringUni(text, bytes / 2);
            }
            finally { Marshal.FreeHGlobal(b); }
        }
    }
}
