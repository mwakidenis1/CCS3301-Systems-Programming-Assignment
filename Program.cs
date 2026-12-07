using System;
using System.Windows.Forms;

namespace TinyOS
{
    // Entry point. Windows Forms apps must run on a Single-Threaded Apartment (STA) thread
    // because the Windows UI message loop and COM dialogs (folder browser etc.) require it.
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainMenuForm());
        }
    }
}

