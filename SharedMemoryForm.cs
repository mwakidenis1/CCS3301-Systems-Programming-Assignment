using System;
using System.Drawing;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE: SHARED MEMORY - Bay & Gate State
    // Shared memory lets multiple processes read/write the same physical RAM
    // region without copying data through the kernel on every access. In
    // Windows this is a memory-mapped file (CreateFileMapping / MapViewOfFile
    // via P/Invoke to kernel32.dll), wrapped by System.IO.MemoryMappedFiles.
    // A named Mutex (CreateMutex / WaitForSingleObject / ReleaseMutex) guards
    // reads/writes so two gates or a monitor never read half-updated counts or
    // over-allocate the last bay.
    //
    // BUSINESS ROLE: Total capacity, occupied bay count, available bays by
    // zone, gate status flags, and heartbeat live here so entrance displays
    // and attendant screens get near-instant state reads every tick.
    public class SharedMemoryForm : Form
    {
        // P/Invoke system calls behind the named mutex (shown for education).
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr CreateMutex(IntPtr lpAttributes, bool bInitialOwner, string lpName);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool ReleaseMutex(IntPtr hMutex);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr hObject);

        const uint INFINITE = 0xFFFFFFFF;
        const uint WAIT_OBJECT_0 = 0;

        const string MapName = "COMMERCIAL PARKING MANAGEMENT SYSTEMBayState";
        const string MutexName = "COMMERCIAL PARKING MANAGEMENT SYSTEMBayStateMutex";
        const int MapSize = 4096; // 4 KB shared page

        readonly TextBox log = Ui.LogBox();
        readonly TextBox zoneBox = new TextBox { Width = 80, Text = "A", Margin = new Padding(4, 9, 4, 4) };
        readonly NumericUpDown totalBox = new NumericUpDown { Minimum = 1, Maximum = 9999, Value = 50, Width = 70, Margin = new Padding(4, 9, 4, 4) };
        readonly NumericUpDown occBox = new NumericUpDown { Minimum = 0, Maximum = 9999, Value = 12, Width = 70, Margin = new Padding(4, 9, 4, 4) };
        readonly Label stateLabel = new Label { AutoSize = true, Margin = new Padding(8, 12, 4, 4), Text = "Shared bay state: not attached" };

        public SharedMemoryForm()
        {
            Text = "COMMERCIAL PARKING MANAGEMENT SYSTEM - Shared Memory (Bay & Gate State)";
            Size = new Size(820, 520);

            var bar = Ui.Bar(
                new Label { Text = "Zone:", AutoSize = true, Margin = new Padding(4, 12, 0, 4) }, zoneBox,
                new Label { Text = "Capacity:", AutoSize = true, Margin = new Padding(4, 12, 0, 4) }, totalBox,
                new Label { Text = "Occupied:", AutoSize = true, Margin = new Padding(4, 12, 0, 4) }, occBox,
                Ui.Btn("Write Shared State", (s, e) => WriteShared(), 120),
                Ui.Btn("Read Shared State", (s, e) => ReadShared(), 110),
                Ui.Btn("Lock / Unlock (Mutex)", (s, e) => ToggleMutex(), 130));

            Controls.Add(stateLabel);
            Controls.Add(log);
            Controls.Add(bar);
        }

        bool mutexLocked;
        IntPtr mutexHandle = IntPtr.Zero;

        void WriteShared()
        {
            try
            {
                using (var mmf = MemoryMappedFile.CreateOrOpen(MapName, MapSize,
                               MemoryMappedFileAccess.ReadWrite))
                {
                    using (var accessor = mmf.CreateViewAccessor())
                    {
                        // Guard with a named mutex so concurrent gates don't corrupt state.
                        IntPtr h = CreateMutex(IntPtr.Zero, false, MutexName);
                        if (h == IntPtr.Zero) { Ui.Log(log, "CreateMutex failed (error " + Marshal.GetLastWin32Error() + ")."); return; }
                        uint waited = WaitForSingleObject(h, 5000);
                        if (waited != WAIT_OBJECT_0) { Ui.Log(log, "Mutex wait timed out/failed."); CloseHandle(h); return; }
                        try
                        {
                            string payload = zoneBox.Text.Trim() + "|" + totalBox.Value + "|" + occBox.Value + "|OPEN|" + DateTime.Now.ToString("HH:mm:ss");
                            byte[] data = Encoding.UTF8.GetBytes(payload + "\0");
                            if (data.Length > MapSize) { Ui.Log(log, "Payload too large for shared page."); ReleaseMutex(h); CloseHandle(h); return; }
                            accessor.WriteArray(0, data, 0, data.Length);
                            stateLabel.Text = "Shared bay state: updated (zone " + zoneBox.Text + ")";
                            Ui.Log(log, "WROTE shared memory (mutex-held): " + payload);
                        }
                        finally
                        {
                            ReleaseMutex(h);
                            CloseHandle(h);
                        }
                    }
                }
            }
            catch (Exception ex) { Ui.Log(log, "Shared memory write failed: " + ex.Message); }
        }

        void ReadShared()
        {
            try
            {
                using (var mmf = MemoryMappedFile.OpenExisting(MapName,
                               MemoryMappedFileRights.ReadWrite))
                {
                    using (var accessor = mmf.CreateViewAccessor())
                    {
                        IntPtr h = CreateMutex(IntPtr.Zero, false, MutexName);
                        if (h == IntPtr.Zero) { Ui.Log(log, "CreateMutex failed (error " + Marshal.GetLastWin32Error() + ")."); return; }
                        uint waited = WaitForSingleObject(h, 5000);
                        if (waited != WAIT_OBJECT_0) { Ui.Log(log, "Mutex wait timed out/failed."); CloseHandle(h); return; }
                        try
                        {
                            var data = new byte[MapSize];
                            accessor.ReadArray(0, data, 0, MapSize);
                            int len = 0;
                            while (len < MapSize && data[len] != 0) len++;
                            string payload = Encoding.UTF8.GetString(data, 0, len);
                            stateLabel.Text = "Shared bay state: " + payload;
                            Ui.Log(log, "READ shared memory (mutex-held): " + payload);
                        }
                        finally
                        {
                            ReleaseMutex(h);
                            CloseHandle(h);
                        }
                    }
                }
            }
            catch (Exception ex) { Ui.Log(log, "Shared memory read failed: " + ex.Message); }
        }

        void ToggleMutex()
        {
            if (!mutexLocked)
            {
                IntPtr h = CreateMutex(IntPtr.Zero, true, MutexName + "_Demo");
                if (h == IntPtr.Zero) { Ui.Log(log, "Demo mutex create failed (error " + Marshal.GetLastWin32Error() + ")."); return; }
                mutexHandle = h;
                mutexLocked = true;
                Ui.Log(log, "Demo mutex ACQUIRED (simulating exclusive gate access).");
            }
            else
            {
                ReleaseMutex(mutexHandle);
                CloseHandle(mutexHandle);
                mutexHandle = IntPtr.Zero;
                mutexLocked = false;
                Ui.Log(log, "Demo mutex RELEASED.");
            }
        }
    }
}

