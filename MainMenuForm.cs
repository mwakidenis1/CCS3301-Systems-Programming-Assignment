using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TinyOS
{
    // Main menu: COMMERCIAL PARKING MANAGEMENT SYSTEM dashboard - opens each parking/OS-concept module.
    public class MainMenuForm : Form
    {
        public MainMenuForm()
        {
            Text = "COMMERCIAL PARKING MANAGEMENT SYSTEM - Commercial Parking Management";
            Size = new Size(600, 720);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            var title = new Label
            {
                Text = "COMMERCIAL PARKING MANAGEMENT SYSTEM", Font = new Font("Segoe UI", 20, FontStyle.Bold),
                Dock = DockStyle.Top, Height = 50, TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.DarkGreen
            };
            var sub = new Label
            {
                Text = "Gate Control · Shared Bay State · Message Queues · Sockets · OS Concepts Lab",
                Dock = DockStyle.Top, Height = 24, TextAlign = ContentAlignment.MiddleCenter
            };

            // Branded banner image so the dashboard is not a plain page.
            var banner = new PictureBox
            {
                Dock = DockStyle.Top,
                Height = 200,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "licensed-image.jpg"))
            };

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(70, 15, 0, 0), WrapContents = false
            };
            panel.Controls.Add(Ui.Btn("1. Process Management - Gate Controller", (s, e) => Open(new ProcessForm()), 360));
            panel.Controls.Add(Ui.Btn("2. IPC - Gate & Billing Message Queue", (s, e) => Open(new IpcForm()), 360));
            panel.Controls.Add(Ui.Btn("3. Shared Memory - Bay & Gate State", (s, e) => Open(new SharedMemoryForm()), 360));
            panel.Controls.Add(Ui.Btn("4. Sockets - External Sensor / Attendant", (s, e) => Open(new SocketForm()), 360));
            panel.Controls.Add(Ui.Btn("5. Memory Mgmt - Transaction Buffers", (s, e) => Open(new MemoryForm()), 360));
            panel.Controls.Add(Ui.Btn("6. I/O Subsystem - Receipt Printer & Logs", (s, e) => Open(new IoForm()), 360));
            panel.Controls.Add(Ui.Btn("7. File Subsystem - Logs & Reports", (s, e) => Open(new FileForm()), 360));
            panel.Controls.Add(Ui.Btn("Exit", (s, e) => Close(), 360));
            foreach (Control c in panel.Controls) c.Height = 46;

            Controls.Add(panel);
            Controls.Add(sub);
            Controls.Add(title);
            Controls.Add(banner);
        }

        private void Open(Form f)
        {
            try { f.StartPosition = FormStartPosition.CenterScreen; f.Show(this); }
            catch (Exception ex) { MessageBox.Show("Could not open module: " + ex.Message); }
        }
    }
}
