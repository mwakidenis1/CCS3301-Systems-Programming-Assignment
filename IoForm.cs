using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE: I/O SUBSYSTEM - Receipt Printer & Durable Log Writes
    // The OS hides hardware behind drivers and presents devices (disks, USB,
    // receipt printers, scanners) as volumes/files. Programs do not touch
    // hardware directly; they ask the OS, which uses drivers and system calls
    // (CreateFile / ReadFile / WriteFile) and the OS cache.
    //
    // BUSINESS ROLE: Receipt printer output and durable transaction-log writes
    // are modeled as timed file I/O through the OS volume manager (DriveInfo),
    // showing programs talk to hardware via the OS. Each write is timed to
    // expose OS cache behavior and byte counts.
    public class IoForm : Form
    {
        readonly DataGridView grid = new DataGridView();
        readonly TextBox log = Ui.LogBox();
        readonly string receiptFile = Path.Combine(Path.GetTempPath(), "COMMERCIAL PARKING MANAGEMENT SYSTEM_receipt.txt");

        public IoForm()
        {
            Text = "COMMERCIAL PARKING MANAGEMENT SYSTEM - I/O Subsystem (Receipt Printer & Logs)";
            Size = new Size(840, 520);
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            foreach (var c in new[] { "Drive", "Type", "Format", "Total", "Free", "Ready" }) grid.Columns.Add(c, c);

            var bar = Ui.Bar(Ui.Btn("Refresh Drives", (s, e) => LoadDrives()),
                             Ui.Btn("Print Receipt", (s, e) => WriteReceipt()),
                             Ui.Btn("Read / Scan Log", (s, e) => ReadReceipt()));
            Controls.Add(grid);
            Controls.Add(log);
            Controls.Add(bar);
            LoadDrives();
        }

        void LoadDrives()
        {
            grid.Rows.Clear();
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.IsReady)
                        grid.Rows.Add(d.Name, d.DriveType, d.DriveFormat, Ui.Size(d.TotalSize), Ui.Size(d.AvailableFreeSpace), "Yes");
                    else
                        grid.Rows.Add(d.Name, d.DriveType, "-", "-", "-", "No");
                }
                catch (Exception ex) { grid.Rows.Add(d.Name, d.DriveType, "error", "-", "-", ex.Message); }
            }
            Ui.Log(log, "Found " + grid.Rows.Count + " drive(s).");
        }

        void WriteReceipt()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("=== COMMERCIAL PARKING MANAGEMENT SYSTEM Receipt ===");
                sb.AppendLine("Gate: A");
                sb.AppendLine("Date: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("Plate: KDA 123A");
                sb.AppendLine("Duration: 2h 15m");
                sb.AppendLine("Fee: $8.00");
                sb.AppendLine("Thank you for parking!");
                byte[] data = Encoding.UTF8.GetBytes(sb.ToString());
                var sw = Stopwatch.StartNew();
                File.WriteAllBytes(receiptFile, data);
                sw.Stop();
                Ui.Log(log, $"PRINT receipt {data.Length} bytes to {receiptFile} in {sw.Elapsed.TotalMilliseconds:0.###} ms");
            }
            catch (Exception ex) { Ui.Log(log, "Print failed: " + ex.Message); }
        }

        void ReadReceipt()
        {
            try
            {
                if (!File.Exists(receiptFile)) { Ui.Log(log, "Receipt missing. Print one first."); return; }
                var sw = Stopwatch.StartNew();
                byte[] data = File.ReadAllBytes(receiptFile);
                sw.Stop();
                Ui.Log(log, $"SCAN/READ receipt {data.Length} bytes in {sw.Elapsed.TotalMilliseconds:0.###} ms");
            }
            catch (Exception ex) { Ui.Log(log, "Read failed: " + ex.Message); }
        }
    }
}

