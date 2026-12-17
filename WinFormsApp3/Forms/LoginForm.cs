using System;
using System.Drawing;
using System.Windows.Forms;
using WinFormsApp3.Data;
using WinFormsApp3.Models;

namespace WinFormsApp3.Forms
{
    public class LoginForm : Form
    {
        private readonly TextBox txtLogin = new() { PlaceholderText = "Логин", Location = new Point(40, 30), Width = 220 };
        private readonly TextBox txtPass = new() { PlaceholderText = "Пароль", UseSystemPasswordChar = true, Location = new Point(40, 70), Width = 220 };
        private readonly Button btnOk = new() { Text = "Войти", Location = new Point(40, 110), Width = 220, Height = 35 };
        private readonly UserRepository _userRepo = new();
        public AppUser? CurrentUser { get; private set; }

        public LoginForm()
        {
            Text = "Вход в систему";
            ClientSize = new Size(300, 175);
            StartPosition = FormStartPosition.CenterScreen;
            AcceptButton = btnOk;
            Controls.AddRange(new Control[] { txtLogin, txtPass, btnOk });

            btnOk.Click += async (s, e) =>
            {
                try
                {
                    var user = await _userRepo.AuthenticateAsync(txtLogin.Text, txtPass.Text);
                    if (user != null)
                    {
                        CurrentUser = user;
                        DialogResult = DialogResult.OK;
                    }
                    else
                    {
                        MessageBox.Show("Неверный логин или пароль", "Ошибка авторизации", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка подключения к БД: " + ex.Message, "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
        }
    }
}
