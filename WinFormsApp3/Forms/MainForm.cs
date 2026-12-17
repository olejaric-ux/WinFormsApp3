using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WinFormsApp3.Data;
using WinFormsApp3.Models;
using WinFormsApp3.Services;

namespace WinFormsApp3.Forms
{
    public class MainForm : Form
    {
        private readonly AppUser _user;
        private readonly BookRepository _bookRepo = new();
        private readonly WarehouseRepository _whRepo = new();
        private List<Book> _books = new();

        private readonly DataGridView dgv = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        private readonly TextBox txtSearch = new() { PlaceholderText = "Поиск...", Width = 180 };
        private readonly ComboBox cmbWh = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
        private readonly Button btnFind = new() { Text = "Найти", AutoSize = true };
        private readonly Button btnAdd = new() { Text = "+ Добавить", AutoSize = true };
        private readonly Button btnEdit = new() { Text = "Изменить", AutoSize = true };
        private readonly Button btnDel = new() { Text = "Удалить", AutoSize = true };
        private readonly Button btnMove = new() { Text = "Приход/Расход", AutoSize = true };
        private readonly Button btnSort = new() { Text = "Сорт. по цене", AutoSize = true };
        private readonly Button btnRep = new() { Text = "Дефицит", AutoSize = true };
        private readonly Button btnWh = new() { Text = "Склады", AutoSize = true };
        private readonly Button btnDash = new() { Text = "Dashboard", AutoSize = true };
        private readonly Button btnUsers = new() { Text = "Пользователи", AutoSize = true };
        private readonly ToolStripStatusLabel lblStatus = new("БД: проверка...");

        public MainForm(AppUser user)
        {
            _user = user;
            Text = $"Склад книг — {_user.FullName} ({_user.RoleName})";
            Size = new Size(1200, 580); StartPosition = FormStartPosition.CenterScreen;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(4) };
            top.Controls.AddRange(new Control[] { txtSearch, cmbWh, btnFind, btnAdd, btnEdit, btnDel, btnMove, btnSort, btnRep, btnWh, btnDash, btnUsers });
            var strip = new StatusStrip(); strip.Items.Add(lblStatus);
            Controls.AddRange(new Control[] { dgv, top, strip });

            btnAdd.Enabled = btnEdit.Enabled = _user.HasAccess(AppOperation.EditBook);
            btnDel.Enabled = _user.HasAccess(AppOperation.DeleteBook);
            btnMove.Enabled = _user.HasAccess(AppOperation.MoveStock);
            btnUsers.Enabled = _user.HasAccess(AppOperation.ManageUsers);

            Load += async (s, e) => { await LoadWh(); await LoadBooks(); };
            btnFind.Click += async (s, e) => await LoadBooks();
            cmbWh.SelectedIndexChanged += async (s, e) => await LoadBooks();
            btnAdd.Click += async (s, e) => { if (new BookEditForm().ShowDialog() == DialogResult.OK) await LoadBooks(); };
            btnEdit.Click += async (s, e) => { if (dgv.CurrentRow?.DataBoundItem is Book b && new BookEditForm(b).ShowDialog() == DialogResult.OK) await LoadBooks(); };
            btnDel.Click += async (s, e) => await DelBook();
            btnMove.Click += async (s, e) => { if (dgv.CurrentRow?.DataBoundItem is Book b && new MovementForm(b, _user).ShowDialog() == DialogResult.OK) await LoadBooks(); };
            btnSort.Click += (s, e) => Bind(new List<Book>(Algorithms.SortByPriceBubble(_books.ToArray())));
            btnRep.Click += (s, e) => { Report r = new LowStockReport(); MessageBox.Show(r.BuildText(_books), r.Title); };
            btnWh.Click += async (s, e) => await ShowWhSummary();
            btnDash.Click += (s, e) => new DashboardForm(_books, cmbWh.Text).ShowDialog();
            btnUsers.Click += (s, e) => new UsersForm().ShowDialog();
        }

        private async Task LoadWh()
        {
            var items = new List<LookupItem> { new(0, "Все склады") };
            foreach (var w in await _whRepo.GetAllAsync()) items.Add(new LookupItem(w.Id, w.Name));
            cmbWh.DataSource = items;
        }

        private async Task LoadBooks()
        {
            try
            {
                int? wId = cmbWh.SelectedItem is LookupItem li && li.Id > 0 ? li.Id : null;
                _books = await _bookRepo.SearchAsync(txtSearch.Text, wId);
                Bind(_books);
                lblStatus.Text = $"БД: подключено | Книг: {_books.Count}"; lblStatus.ForeColor = Color.DarkGreen;
            }
            catch (Exception ex) { lblStatus.Text = "БД: ошибка"; lblStatus.ForeColor = Color.DarkRed; MessageBox.Show(ex.Message); }
        }

        private void Bind(List<Book> list)
        {
            dgv.DataSource = null; dgv.DataSource = list;
            foreach (var col in new[] { "AuthorId", "PublisherId", "CategoryId" })
                if (dgv.Columns[col] != null) dgv.Columns[col].Visible = false;
            foreach (DataGridViewRow row in dgv.Rows)
                if (row.DataBoundItem is Book b && b.IsLowStock) row.DefaultCellStyle.BackColor = Color.MistyRose;
        }

        private async Task DelBook()
        {
            if (!_user.HasAccess(AppOperation.DeleteBook) || dgv.CurrentRow?.DataBoundItem is not Book b) return;
            try { await _bookRepo.DeleteAsync(b.Id); await LoadBooks(); }
            catch { MessageBox.Show("Нельзя удалить: по книге есть движения товара!", "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private async Task ShowWhSummary()
        {
            var sb = new StringBuilder("СВОДКА ПО СКЛАДАМ:\n\n");
            foreach (var x in await _whRepo.GetSummaryAsync())
                sb.AppendLine($"• {x.Warehouse}: {x.BooksCount} наим., {x.TotalCopies} экз.");
            MessageBox.Show(sb.ToString(), "Склады");
        }
    }
}
