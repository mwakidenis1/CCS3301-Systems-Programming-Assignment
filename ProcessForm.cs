using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE 1: PROCESS MANAGEMENT
    // A process is a running program with its own address space and a unique Process ID (PID).
    // The OS kernel creates, schedules, suspends and terminates processes. Here we use .NET's
    // System.Diagnostics.Process (wrapping CreateProcess / TerminateProcess) plus native ntdll
    // calls to suspend/resume all threads of a process.
    public class ProcessForm : Form
    {
        // P/Invoke: OpenProcess gets a kernel HANDLE to a process with the requested access rights.
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);
        // Undocumented-but-stable ntdll calls that suspend/resume every thread in a process.
        [DllImport("ntdll.dll")]
        static extern int NtSuspendProcess(IntPtr h);
        [DllImport("ntdll.dll")]
        static extern int NtResumeProcess(IntPtr h);
        const uint PROCESS_SUSPEND_RESUME = 0x0800;

        readonly DataGridView grid = new DataGridView();
        readonly TextBox log = Ui.LogBox();
        readonly TextBox startBox = new TextBox { Text = "notepad.exe", Width = 140, Margin = new Padding(4, 9, 4, 4) };

        public ProcessForm()
        {
            Text = "TINY OS - Process Management";
            Size = new Size(760, 600);

            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns.Add("Name", "Process Name");
            grid.Columns.Add("PID", "PID");
            grid.Columns.Add("Mem", "Working Set");

            var bar = Ui.Bar(
                Ui.Btn("Refresh", (s, e) => LoadProcesses(), 90),
                startBox,
                Ui.Btn("Start", (s, e) => StartProc(), 70),
                Ui.Btn("Stop", (s, e) => StopProc(), 70),
                Ui.Btn("Suspend", (s, e) => SuspendResume(true), 80),
                Ui.Btn("Resume", (s, e) => SuspendResume(false), 80));

            Controls.Add(grid);
            Controls.Add(log);
            Controls.Add(bar);
            LoadProcesses();
        }

        void LoadProcesses()
        {
            try
            {
                grid.Rows.Clear();
                foreach (var p in Process.GetProcesses().OrderBy(p => p.ProcessName))
                {
                    string mem;
                    try { mem = Ui.Size(p.WorkingSet64); } catch { mem = "n/a"; }
                    grid.Rows.Add(p.ProcessName, p.Id, mem);
                    p.Dispose();
                }
                Ui.Log(log, "Loaded " + grid.Rows.Count + " processes.");
            }
            catch (Exception ex) { Ui.Log(log, "Error listing processes: " + ex.Message); }
        }

        int? SelectedPid()
        {
            if (grid.SelectedRows.Count == 0) { Ui.Log(log, "Select a process first."); return null; }
            return Convert.ToInt32(grid.SelectedRows[0].Cells["PID"].Value);
        }

        void StartProc()
        {
            try
            {
                // Process.Start asks the OS (CreateProcess) to load the program into a new process.
                var p = Process.Start(startBox.Text.Trim());
                Ui.Log(log, "Started " + startBox.Text + (p != null ? " (PID " + p.Id + ")" : ""));
                LoadProcesses();
            }
            catch (Win32Exception ex) { Ui.Log(log, "Start failed/cancelled: " + ex.Message); }
            catch (Exception ex) { Ui.Log(log, "Start failed: " + ex.Message); }
        }

        void StopProc()
        {
            var pid = SelectedPid(); if (pid == null) return;
            if (MessageBox.Show("Stop process PID " + pid + "?", "Confirm", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try
            {
                using (var p = Process.GetProcessById(pid.Value))
                {
                    // Polite first: send WM_CLOSE to the main window. Force-kill if it doesn't exit.
                    if (p.CloseMainWindow() && p.WaitForExit(3000))
                        Ui.Log(log, "Process " + pid + " closed gracefully.");
                    else { p.Kill(); Ui.Log(log, "Process " + pid + " terminated (Kill)."); }
                }
            }
            catch (Exception ex) { Ui.Log(log, "Stop failed: " + ex.Message); }
            LoadProcesses();
        }

        void SuspendResume(bool suspend)
        {
            var pid = SelectedPid(); if (pid == null) return;
            IntPtr h = IntPtr.Zero;
            try
            {
                h = OpenProcess(PROCESS_SUSPEND_RESUME, false, pid.Value);
                if (h == IntPtr.Zero) { Ui.Log(log, "Access denied opening PID " + pid + " (error " + Marshal.GetLastWin32Error() + ")."); return; }
                int status = suspend ? NtSuspendProcess(h) : NtResumeProcess(h);
                Ui.Log(log, status == 0
                    ? (suspend ? "Suspended" : "Resumed") + " PID " + pid
                    : "Operation failed, NTSTATUS 0x" + status.ToString("X"));
            }
            catch (Exception ex) { Ui.Log(log, "Error: " + ex.Message); }
            finally { if (h != IntPtr.Zero) CloseHandle(h); }
        }
    }
}
