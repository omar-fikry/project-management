using System;
using System.Windows.Forms;

namespace ProjectManagerUI
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Change Form1() to your new class name here:
            Application.Run(new MainForm());
        }
    }
}