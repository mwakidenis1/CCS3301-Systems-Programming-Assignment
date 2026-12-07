using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE: FILE SUBSYSTEM - Durable Transaction Logs & History Reports
    // The file system organises disk blocks into named files and directories,
    // storing metadata (size, timestamps, attributes). System.IO calls map to
    // Win32 file APIs (CreateFile, CopyFile, MoveFile, DeleteFile,
    // CreateDirectory, GetFileAttributes).
    //
    // BUSINESS ROLE: Transaction logs, history CSV, and receipts are created,
    // read, appended, copied, moved, and deleted here. This shows how a
    // business program persists data through the OS file-system layer with
    // try/catch so a cancelled or denied action never crashes the app.
    public class FileForm : Form
    {
        readonly TextBox pathBox = new TextBox { Width = 440, Margin = new Padding(4, 9, 4, 4) };
        readonly TextBox editor = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Consolas", 10) };
        readonly TextBox log = Ui.LogBox();

        public FileForm()
        {
            Text = "COMMERCIAL PARKING MANAGEMENT SYSTEM - File Subsystem (Logs & Reports)";
            Size = new Size(880, 620);
            pathBox.Text = Path.Combine(Path.GetTempPath(), "COMMERCIAL PARKING MANAGEMENT SYSTEM_transaction.log");

            var bar1 = Ui.Bar(new Label { Text = "Path:", AutoSize = true, Margin = new Padding(4, 12, 0, 4) }, pathBox,
                Ui.Btn("Browse File", (s, e) => BrowseFile(), 100),
                Ui.Btn("Browse Folder", (s, e) => BrowseFolder(), 110));
            var bar2 = Ui.Bar(
                Ui.Btn("Create Log", (s, e) => Do("Create log", () => { using (File.Create(P)) { } }), 95),
                Ui.Btn("Create Folder", (s, e) => Do("Create folder", () => Directory.CreateDirectory(P)), 105),
                Ui.Btn("Read", (s, e) => Do("Read", () => editor.Text = File.ReadAllText(P)), 70),
                Ui.Btn("Save (Overwrite)", (s, e) => Do("Save", () => File.WriteAllText(P, editor.Text)), 120),
                Ui.Btn("Append Entry", (s, e) => Do("Append", () => File.AppendAllText(P, editor.Text + Environment.NewLine)), 90),
                Ui.Btn("Copy", (s, e) => CopyMove(false), 65),
                Ui.Btn("Move", (s, e) => CopyMove(true), 65),
                Ui.Btn("Delete", (s, e) => Delete(), 70),
                Ui.Btn("Info", (s, e) => ShowInfo(), 60));

            Controls.Add(editor);
            Controls.Add(log);
            Controls.Add(bar2);
            Controls.Add(bar1);
        }

        string P => pathBox.Text.Trim();

        // Every action goes through here so errors are logged and never crash the app.
        void Do(string name, Action action)
        {
            try { action(); Ui.Log(log, name + " OK: " + P); }
            catch (Exception ex) { Ui.Log(log, name + " failed: " + ex.Message); }
        }

        void BrowseFile()
        {
            using (var d = new OpenFileDialog { CheckFileExists = false })
                if (d.ShowDialog(this) == DialogResult.OK) pathBox.Text = d.FileName;
                else Ui.Log(log, "Browse cancelled.");
        }

        void BrowseFolder()
        {
            using (var d = new FolderBrowserDialog())
                if (d.ShowDialog(this) == DialogResult.OK) pathBox.Text = d.SelectedPath;
                else Ui.Log(log, "Browse cancelled.");
        }

        void CopyMove(bool move)
        {
            if (!File.Exists(P)) { Ui.Log(log, "Source file does not exist."); return; }
            using (var d = new SaveFileDialog { FileName = Path.GetFileName(P), Title = move ? "Move to" : "Copy to" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) { Ui.Log(log, "Cancelled."); return; }
                try
                {
                    if (move) { File.Move(P, d.FileName); pathBox.Text = d.FileName; Ui.Log(log, "Moved to " + d.FileName); }
                    else { File.Copy(P, d.FileName, true); Ui.Log(log, "Copied to " + d.FileName); }
                }
                catch (Exception ex) { Ui.Log(log, (move ? "Move" : "Copy") + " failed: " + ex.Message); }
            }
        }

        void Delete()
        {
            if (MessageBox.Show("Delete " + P + "?", "Confirm", MessageBoxButtons.YesNo) != DialogResult.Yes) { Ui.Log(log, "Delete cancelled."); return; }
            Do("Delete", () =>
            {
                if (File.Exists(P)) File.Delete(P);
                else if (Directory.Exists(P)) Directory.Delete(P, false); // only empty folders, for safety
                else throw new FileNotFoundException("Nothing found at path.");
            });
        }

        void ShowInfo()
        {
            try
            {
                FileSystemInfo fi = File.Exists(P) ? new FileInfo(P) : (FileSystemInfo)new DirectoryInfo(P);
                if (!fi.Exists) { Ui.Log(log, "Path does not exist."); return; }
                string size = fi is FileInfo f ? Ui.Size(f.Length) : "(folder)";
                Ui.Log(log, $"INFO {fi.FullName} | Size: {size} | Created: {fi.CreationTime} | Modified: {fi.LastWriteTime} | Attributes: {fi.Attributes}");
            }
            catch (Exception ex) { Ui.Log(log, "Info failed: " + ex.Message); }
        }
    }
}

