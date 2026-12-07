using System;
using System.Drawing;
using System.Windows.Forms;

namespace TinyOS
{
    // Main menu: opens each OS-concept module in its own window.
    public class MainMenuForm : Form
    {
        public MainMenuForm()
        {
            Text = "TINY OS - Main Menu";
            Size = new Size(420, 470);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            var title = new Label
            {
                Text = "TINY OS", Font = new Font("Segoe UI", 22, FontStyle.Bold),
                Dock = DockStyle.Top, Height = 60, TextAlign = ContentAlignment.MiddleCenter
            };
            var sub = new Label
            {
                Text = "Operating System Concepts Lab", Dock = DockStyle.Top, Height = 25,
                TextAlign = ContentAlignment.MiddleCenter
            };

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(60, 15, 0, 0), WrapContents = false
            };
            panel.Controls.Add(Ui.Btn("1. Process Management", (s, e) => Open(new ProcessForm()), 280));
            panel.Controls.Add(Ui.Btn("2. Inter-Process Communication", (s, e) => Open(new IpcForm()), 280));
            panel.Controls.Add(Ui.Btn("3. Memory Management", (s, e) => Open(new MemoryForm()), 280));
            panel.Controls.Add(Ui.Btn("4. I/O Subsystem", (s, e) => Open(new IoForm()), 280));
            panel.Controls.Add(Ui.Btn("5. File Subsystem", (s, e) => Open(new FileForm()), 280));
            panel.Controls.Add(Ui.Btn("Exit", (s, e) => Close(), 280));
            foreach (Control c in panel.Controls) c.Height = 42;

            Controls.Add(panel);
            Controls.Add(sub);
            Controls.Add(title);
        }

        private void Open(Form f)
        {
            try { f.StartPosition = FormStartPosition.CenterScreen; f.Show(this); }
            catch (Exception ex) { MessageBox.Show("Could not open module: " + ex.Message); }
        }
    }
}
