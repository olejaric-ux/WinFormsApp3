using Npgsql;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using WinFormsApp3.Data;
using WinFormsApp3.Models;

namespace WinFormsApp3.Forms
{
    public class BookEditForm : Form
    {
        private readonly Book _b;
        private readonly BookRepository _repo = new();
        private readonly TextBox txtIsbn = new() { Location = new Point(130, 15), Width = 210 };
        private readonly TextBox txtTitle = new() { Location = new Point(130, 48), Width = 210 };
        private readonly ComboBox cmbAuthor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(130, 81), Width = 210 };
        private readonly ComboBox cmbPub = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(130, 114), Width = 210 };
        private readonly ComboBox cmbCat = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(130, 147), Width = 210 };
        private readonly ComboBox cmbWh = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(130, 180), Width = 210 };
        private readonly NumericUpDown nudYear = new() { Minimum = 1450, Maximum = 2100, Value = 2024, Location = new Point(130, 213), Width = 90 };
        private readonly NumericUpDown nudPrice = new() { Minimum = 1, Maximum = 100000, DecimalPlaces = 2, Value = 500, Location = new Point(130, 246), Width = 90 };
        private readonly NumericUpDown nudQty = new() { Minimum = 0, Maximum = 10000, Value = 10, Location = new Point(130, 279), Width = 90 };
        private readonly NumericUpDown nudMin = new() { Minimum = 0, Maximum = 10000, Value = 5, Location = new Point(130, 312), Width = 90 };
        private readonly TextBox txtShelf = new() { Location = new Point(130, 345), Width = 90 };
        private readonly Button btnSave = new() { Text = "Сохранить", Location = new Point(130, 385), Width = 210, Height = 32 };

        public BookEditForm(Book? existing = null)
        {
            _b = existing ?? new Book();
            Text = _b.Id == 0 ? "Новая книга" : "Редактирование";
            ClientSize = new Size(365, 435);
            StartPosition = FormStartPosition.CenterParent;

            string[] names = { "ISBN:", "Название:", "Автор:", "Издательство:", "Категория:", "Склад:", "Год:", "Цена:", "Остаток:", "Мин. остаток:", "Полка:" };
            for (int i = 0; i < names.Length; i++)
                Controls.Add(new Label { Text = names[i], Location = new Point(15, 18 + i * 33), AutoSize = true });

            Controls.AddRange(new Control[] { txtIsbn, txtTitle, cmbAuthor, cmbPub, cmbCat, cmbWh, nudYear, nudPrice, nudQty, nudMin, txtShelf, btnSave });

            Load += async (s, e) =>
            {
                cmbAuthor.DataSource = await _repo.GetLookupAsync("SELECT author_id, full_name FROM authors ORDER BY full_name");
                cmbPub.DataSource = await _repo.GetLookupAsync("SELECT publisher_id, name FROM publishers ORDER BY name");
                cmbCat.DataSource = await _repo.GetLookupAsync("SELECT category_id, name FROM categories ORDER BY name");
                cmbWh.DataSource = await _repo.GetLookupAsync("SELECT warehouse_id, name FROM warehouses ORDER BY warehouse_id");

                if (_b.Id != 0)
                {
                    txtIsbn.Text = _b.Isbn; txtTitle.Text = _b.Title;
                    nudYear.Value = _b.YearPublished; nudPrice.Value = _b.Price;
                    nudQty.Value = _b.Quantity; nudQty.Enabled = false;
                    nudMin.Value = _b.MinQuantity; txtShelf.Text = _b.Shelf;
                    SelectId(cmbAuthor, _b.AuthorId); SelectId(cmbPub, _b.PublisherId);
                    SelectId(cmbCat, _b.CategoryId); SelectId(cmbWh, _b.WarehouseId);
                }
            };

            btnSave.Click += async (s, e) =>
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(txtIsbn.Text) || string.IsNullOrWhiteSpace(txtTitle.Text))
                        throw new ArgumentException("Заполните ISBN и название.");
                    if (await _repo.ExistsIsbnAsync(txtIsbn.Text, _b.Id))
                        throw new ArgumentException("Такой ISBN уже существует!");

                    _b.Isbn = txtIsbn.Text; _b.Title = txtTitle.Text;
                    _b.AuthorId = ((LookupItem)cmbAuthor.SelectedItem!).Id;
                    _b.PublisherId = ((LookupItem)cmbPub.SelectedItem!).Id;
                    _b.CategoryId = ((LookupItem)cmbCat.SelectedItem!).Id;
                    _b.WarehouseId = ((LookupItem)cmbWh.SelectedItem!).Id;
                    _b.YearPublished = (int)nudYear.Value; _b.Price = nudPrice.Value;
                    if (_b.Id == 0) _b.Quantity = (int)nudQty.Value;
                    _b.MinQuantity = (int)nudMin.Value; _b.Shelf = txtShelf.Text;

                    await _repo.SaveAsync(_b);
                    DialogResult = DialogResult.OK;
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
        }

        private static void SelectId(ComboBox c, int id)
        {
            foreach (LookupItem x in c.Items) if (x.Id == id) { c.SelectedItem = x; break; }
        }
    }

    public class MovementForm : Form
    {
        private readonly MovementRepository _repo = new();
        private readonly ComboBox cmbType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(125, 65), Width = 195 };
        private readonly NumericUpDown nudQty = new() { Minimum = 1, Maximum = 10000, Value = 1, Location = new Point(125, 100), Width = 195 };
        private readonly TextBox txtComm = new() { Location = new Point(125, 135), Width = 195 };
        private readonly Button btnOk = new() { Text = "Провести", Location = new Point(125, 175), Width = 195, Height = 32 };

        public MovementForm(Book b, AppUser u)
        {
            Text = "Движение товара"; ClientSize = new Size(345, 225); StartPosition = FormStartPosition.CenterParent;
            Controls.AddRange(new Control[]
            {
                new Label { Text = $"{b.Title} [{b.WarehouseName}] — {b.Quantity} шт.", Location = new Point(15, 15), AutoSize = true },
                new Label { Text = "Тип:", Location = new Point(15, 68), AutoSize = true },
                new Label { Text = "Кол-во:", Location = new Point(15, 103), AutoSize = true },
                new Label { Text = "Коммент.:", Location = new Point(15, 138), AutoSize = true },
                cmbType, nudQty, txtComm, btnOk
            });

            cmbType.Items.AddRange(new object[] { new LookupItem(1, "Приход (IN)"), new LookupItem(2, "Расход (OUT)"), new LookupItem(3, "Списание (WRITE_OFF)") });
            cmbType.SelectedIndex = 0;

            btnOk.Click += async (s, e) =>
            {
                try
                {
                    string t = ((LookupItem)cmbType.SelectedItem!).Id switch { 1 => MovementTypes.In, 2 => MovementTypes.Out, _ => MovementTypes.WriteOff };
                    await _repo.AddMovementAsync(new StockMovement { BookId = b.Id, WarehouseId = b.WarehouseId, UserId = u.Id, MovementType = t, Quantity = (int)nudQty.Value, Comment = txtComm.Text });
                    DialogResult = DialogResult.OK;
                }
                catch (PostgresException ex) { MessageBox.Show(ex.MessageText, "Ошибка склада", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
        }
    }

    public class UsersForm : Form
    {
        private readonly UserRepository _repo = new();
        private readonly DataGridView dgv = new() { Dock = DockStyle.Top, Height = 180, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        private readonly TextBox txtLog = new() { PlaceholderText = "Логин", Location = new Point(10, 195), Width = 110 };
        private readonly TextBox txtPass = new() { PlaceholderText = "Пароль", Location = new Point(128, 195), Width = 110 };
        private readonly TextBox txtName = new() { PlaceholderText = "ФИО", Location = new Point(246, 195), Width = 170 };
        private readonly ComboBox cmbRole = new() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(424, 195), Width = 120 };
        private readonly Button btnAdd = new() { Text = "Добавить", Location = new Point(552, 193), Width = 95, Height = 26 };

        public UsersForm()
        {
            Text = "Пользователи"; ClientSize = new Size(660, 235); StartPosition = FormStartPosition.CenterParent;
            cmbRole.Items.AddRange(new object[] { new LookupItem(1, "Администратор"), new LookupItem(2, "Кладовщик"), new LookupItem(3, "Менеджер") });
            cmbRole.SelectedIndex = 1;
            Controls.AddRange(new Control[] { dgv, txtLog, txtPass, txtName, cmbRole, btnAdd });

            Load += async (s, e) => await Reload();
            btnAdd.Click += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtLog.Text) || string.IsNullOrWhiteSpace(txtPass.Text)) return;
                await _repo.AddUserAsync(txtLog.Text, txtPass.Text, txtName.Text, ((LookupItem)cmbRole.SelectedItem!).Id);
                txtLog.Clear(); txtPass.Clear(); txtName.Clear();
                await Reload();
            };
        }

        private async Task Reload()
        {
            var data = await _repo.GetAllAsync();
            dgv.DataSource = data.ConvertAll(u => new { u.Id, Логин = u.Login, ФИО = u.FullName, Роль = u.RoleName, Активен = u.IsActive });
        }
    }
}
