using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE 3: MEMORY MANAGEMENT
    // The OS gives each process virtual memory; pages actually in RAM form its "working set".
    // .NET adds a managed heap cleaned by the Garbage Collector (GC). Allocating arrays grows the
    // heap; releasing references + GC.Collect() returns memory. GlobalMemoryStatusEx (kernel32)
    // reports whole-system physical memory.
    public class MemoryForm : Form
    {
        [StructLayout(LayoutKind.Sequential)]
        class MEMORYSTATUSEX
        {
            public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile,
                         ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX m);

        readonly List<byte[]> blocks = new List<byte[]>();
        readonly Label info = new Label { Dock = DockStyle.Fill, Font = new Font("Consolas", 10), Padding = new Padding(10) };
        readonly NumericUpDown sizeMb = new NumericUpDown { Minimum = 10, Maximum = 50, Value = 10, Increment = 10, Width = 60, Margin = new Padding(4, 9, 4, 4) };
        readonly TextBox log = Ui.LogBox();
        readonly Timer timer = new Timer { Interval = 1000 };

        public MemoryForm()
        {
            Text = "TINY OS - Memory Management";
            Size = new Size(640, 520);
            var bar = Ui.Bar(new Label { Text = "Block MB:", AutoSize = true, Margin = new Padding(4, 12, 0, 4) }, sizeMb,
                Ui.Btn("Allocate", (s, e) => Allocate(), 90),
                Ui.Btn("Release All", (s, e) => Release(), 100),
                Ui.Btn("GC.Collect()", (s, e) => Collect(), 100));
            Controls.Add(info);
            Controls.Add(log);
            Controls.Add(bar);
            timer.Tick += (s, e) => RefreshInfo();
            timer.Start();
            FormClosed += (s, e) => { timer.Stop(); blocks.Clear(); GC.Collect(); };
            RefreshInfo();
        }

        void Allocate()
        {
            try
            {
                int bytes = (int)sizeMb.Value * 1024 * 1024;
                var b = new byte[bytes];
                // Touch every page (4 KB) so the OS really commits it to RAM (working set grows).
                for (int i = 0; i < b.Length; i += 4096) b[i] = 1;
                blocks.Add(b);
                Ui.Log(log, "Allocated " + sizeMb.Value + " MB block (#" + blocks.Count + ").");
            }
            catch (OutOfMemoryException) { Ui.Log(log, "Out of memory! Release some blocks."); }
            catch (Exception ex) { Ui.Log(log, "Allocation error: " + ex.Message); }
            RefreshInfo();
        }

        void Release()
        {
            int n = blocks.Count;
            blocks.Clear(); // references gone -> eligible for garbage collection
            Ui.Log(log, "Released " + n + " block(s). Run GC.Collect() to reclaim now.");
            RefreshInfo();
        }

        void Collect()
        {
            long before = GC.GetTotalMemory(false);
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long after = GC.GetTotalMemory(true);
            Ui.Log(log, "GC freed " + Ui.Size(Math.Max(0, before - after)) + ".");
            RefreshInfo();
        }

        void RefreshInfo()
        {
            try
            {
                var p = Process.GetCurrentProcess(); p.Refresh();
                var m = new MEMORYSTATUSEX();
                string sys = GlobalMemoryStatusEx(m)
                    ? $"System RAM total : {Ui.Size((long)m.ullTotalPhys)}\nSystem RAM free  : {Ui.Size((long)m.ullAvailPhys)}\nMemory load      : {m.dwMemoryLoad}%\n"
                    : "System memory info unavailable\n";
                info.Text = sys +
                    $"\nTINY OS working set : {Ui.Size(p.WorkingSet64)}" +
                    $"\nPrivate bytes       : {Ui.Size(p.PrivateMemorySize64)}" +
                    $"\nGC managed heap     : {Ui.Size(GC.GetTotalMemory(false))}" +
                    $"\nAllocated blocks    : {blocks.Count}";
            }
            catch (Exception ex) { info.Text = "Error: " + ex.Message; }
        }
    }
}
