using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE 4: I/O SUBSYSTEM
    // The OS hides hardware behind drivers and presents devices (disks, USB, network drives)
    // as volumes. DriveInfo queries the volume manager. Reads/writes go through system calls
    // (CreateFile / ReadFile / WriteFile) and the OS cache; we time them with a Stopwatch.
    public class IoForm : Form
    {
        readonly DataGridView grid = new DataGridView();
        readonly TextBox log = Ui.LogBox();
        readonly string testFile = Path.Combine(Path.GetTempPath(), "tinyos_io_test.txt");

        public IoForm()
        {
            Text = "TINY OS - I/O Subsystem";
            Size = new Size(760, 520);
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            foreach (var c in new[] { "Drive", "Type", "Format", "Total", "Free", "Ready" }) grid.Columns.Add(c, c);

            var bar = Ui.Bar(Ui.Btn("Refresh Drives", (s, e) => LoadDrives()),
                             Ui.Btn("Write Test File", (s, e) => WriteTest()),
                             Ui.Btn("Read Test File", (s, e) => ReadTest()));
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

        void WriteTest()
        {
            try
            {
                var sb = new StringBuilder();
                for (int i = 0; i < 1000; i++) sb.AppendLine("TINY OS I/O test line " + i);
                byte[] data = Encoding.UTF8.GetBytes(sb.ToString());
                var sw = Stopwatch.StartNew();
                File.WriteAllBytes(testFile, data);
                sw.Stop();
                Ui.Log(log, $"WRITE {data.Length} bytes to {testFile} in {sw.Elapsed.TotalMilliseconds:0.###} ms");
            }
            catch (Exception ex) { Ui.Log(log, "Write failed: " + ex.Message); }
        }

        void ReadTest()
        {
            try
            {
                if (!File.Exists(testFile)) { Ui.Log(log, "Test file missing. Write it first."); return; }
                var sw = Stopwatch.StartNew();
                byte[] data = File.ReadAllBytes(testFile);
                sw.Stop();
                Ui.Log(log, $"READ {data.Length} bytes in {sw.Elapsed.TotalMilliseconds:0.###} ms");
            }
            catch (Exception ex) { Ui.Log(log, "Read failed: " + ex.Message); }
        }
    }
}
