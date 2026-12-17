using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using WinFormsApp3.Models;
using WinFormsApp3.Services;

namespace WinFormsApp3.Forms
{
    public class DashboardForm : Form
    {
        public DashboardForm(List<Book> books, string whTitle = "Все склады")
        {
            Text = $"Dashboard — {whTitle}"; Size = new Size(800, 480); StartPosition = FormStartPosition.CenterParent;
            Book[] arr = books.ToArray();
            var max = Algorithms.FindMostExpensiveBook(arr);

            var grid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 120, ColumnCount = 3, Padding = new Padding(8) };
            for (int i = 0; i < 3; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3F));
            grid.Controls.Add(Tile("Наименований", $"{arr.Length} поз.", Color.SteelBlue), 0, 0);
            grid.Controls.Add(Tile("Экземпляров", $"{Algorithms.GetTotalQuantity(arr)} шт.", Color.SeaGreen), 1, 0);
            grid.Controls.Add(Tile("Стоимость склада", $"{Algorithms.GetTotalWarehouseValue(arr):N2} ₽", Color.DarkSlateBlue), 2, 0);

            var lbl = new Label { Dock = DockStyle.Top, Height = 30, Padding = new Padding(10, 5, 0, 0), Text = max != null ? $"Самая дорогая: «{max.Title}» — {max.Price:N2} ₽" : "" };
            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                DataSource = books.FindAll(b => b.IsLowStock).ConvertAll(b => new { Склад = b.WarehouseName, Название = b.Title, Остаток = b.Quantity, Минимум = b.MinQuantity })
            };

            Controls.AddRange(new Control[] { dgv, lbl, grid });
        }

        private static Panel Tile(string title, string val, Color c)
        {
            var p = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6), BackColor = c };
            p.Controls.Add(new Label { Text = val, ForeColor = Color.White, Font = new Font("Segoe UI", 16F, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
            p.Controls.Add(new Label { Text = title, ForeColor = Color.WhiteSmoke, Dock = DockStyle.Top, Height = 24, TextAlign = ContentAlignment.MiddleCenter });
            return p;
        }
    }
}
