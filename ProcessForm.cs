using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE 1: PROCESS MANAGEMENT - Gate Controller Process Control
    // A gate controller is a process with its own PID and address space. The
    // OS creates it (CreateProcess), schedules it, and can suspend or terminate
    // it. System.Diagnostics.Process wraps CreateProcess / TerminateProcess.
    // P/Invoke calls to ntdll.dll (NtSuspendProcess / NtResumeProcess) pause or
    // resume every thread of a terminal - the OS is the resource owner granting
    // or withdrawing CPU and memory.
    //
    // BUSINESS ROLE: Launch the gate controller process, inspect running
    // helper processes (receipt viewer, simulator), and stop/suspend/resume
    // the gate controller. Every action is logged as an OS interaction.
    public class ProcessForm : Form
    {
        // P/Invoke: OpenProcess gets a kernel HANDLE to a process with access rights.
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);
        // Undocumented-but-stable ntdll calls that suspend/resume every thread.
        [DllImport("ntdll.dll")]
        static extern int NtSuspendProcess(IntPtr h);
        [DllImport("ntdll.dll")]
        static extern int NtResumeProcess(IntPtr h);
        const uint PROCESS_SUSPEND_RESUME = 0x0800;

        readonly DataGridView grid = new DataGridView();
        readonly TextBox log = Ui.LogBox();
        readonly TextBox startBox = new TextBox { Text = "notepad.exe", Width = 160, Margin = new Padding(4, 9, 4, 4) };

        public ProcessForm()
        {
            Text = "COMMERCIAL PARKING MANAGEMENT SYSTEM - Process Management (Gate Controller)";
            Size = new Size(840, 600);

            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns.Add("Name", "Process / Gate Controller");
            grid.Columns.Add("PID", "PID");
            grid.Columns.Add("Mem", "Working Set");

            var bar = Ui.Bar(
                Ui.Btn("Refresh", (s, e) => LoadProcesses(), 100),
                startBox,
                Ui.Btn("Start Gate Controller", (s, e) => StartProc(), 120),
                Ui.Btn("Stop Process", (s, e) => StopProc(), 100),
                Ui.Btn("Suspend", (s, e) => SuspendResume(true), 90),
                Ui.Btn("Resume", (s, e) => SuspendResume(false), 90));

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
                Ui.Log(log, "Loaded " + grid.Rows.Count + " process(es).");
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
                // Process.Start -> OS CreateProcess: loads the program into a new process.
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

