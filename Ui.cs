using System;
using System.Drawing;
using System.Windows.Forms;

namespace TinyOS
{
    // Small helper to build controls in code (no Designer files needed) and write logs.
    internal static class Ui
    {
        public static Button Btn(string text, EventHandler onClick, int width = 130)
        {
            var b = new Button { Text = text, Width = width, Height = 32, Margin = new Padding(4) };
            b.Click += onClick;
            return b;
        }

        public static FlowLayoutPanel Bar(params Control[] items)
        {
            var p = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6), WrapContents = true };
            p.Controls.AddRange(items);
            return p;
        }

        public static TextBox LogBox()
        {
            return new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Bottom, Height = 150, Font = new Font("Consolas", 9),
                BackColor = Color.Black, ForeColor = Color.LightGreen
            };
        }

        // Thread-safe log write: background threads (e.g. pipe server) must marshal to the UI thread.
        public static void Log(TextBox box, string msg)
        {
            if (box.IsDisposed) return;
            if (box.InvokeRequired) { box.BeginInvoke(new Action(() => Log(box, msg))); return; }
            box.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + Environment.NewLine);
        }

        public static string Size(long bytes)
        {
            string[] u = { "B", "KB", "MB", "GB", "TB" };
            double v = bytes; int i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
            return v.ToString("0.##") + " " + u[i];
        }
    }
}

