using System;
using System.Windows.Forms;
using WinFormsApp3.Forms;

namespace WinFormsApp3
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using var login = new LoginForm();
            if (login.ShowDialog() == DialogResult.OK && login.CurrentUser != null)
                Application.Run(new MainForm(login.CurrentUser));
        }
    }
}
