using System;

namespace WinFormsApp3.Models
{
    public abstract class Entity
    {
        public int Id { get; set; }
        public abstract string GetDescription();
    }

    public class Warehouse : Entity
    {
        public string Name { get; set; } = "";
        public string Address { get; set; } = "";
        public override string GetDescription() => $"{Name} ({Address})";
        public override string ToString() => Name;
    }

    public class Book : Entity
    {
        private decimal _price;
        private int _quantity;
        private int _minQuantity;
        private int _yearPublished = 2024;

        public string Isbn { get; set; } = "";
        public string Title { get; set; } = "";
        public int AuthorId { get; set; } = 1;
        public string AuthorName { get; set; } = "";
        public int PublisherId { get; set; } = 1;
        public string PublisherName { get; set; } = "";
        public int CategoryId { get; set; } = 1;
        public string CategoryName { get; set; } = "";
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; } = "";
        public string Shelf { get; set; } = "";

        public int YearPublished
        {
            get => _yearPublished;
            set => _yearPublished = (value >= 1450 && value <= 2100) ? value : throw new ArgumentException("Год от 1450 до 2100");
        }
        public decimal Price
        {
            get => _price;
            set => _price = value > 0 ? value : throw new ArgumentException("Цена > 0");
        }
        public int Quantity
        {
            get => _quantity;
            set => _quantity = value >= 0 ? value : throw new ArgumentException("Количество >= 0");
        }
        public int MinQuantity
        {
            get => _minQuantity;
            set => _minQuantity = value >= 0 ? value : throw new ArgumentException("Мин. остаток >= 0");
        }

        public bool IsLowStock => Quantity <= MinQuantity;
        public override string GetDescription() => $"{Title} [{WarehouseName}] — {Quantity} шт.";
    }

    public class StockMovement : Entity
    {
        public int BookId { get; set; }
        public int WarehouseId { get; set; }
        public int UserId { get; set; }
        public string MovementType { get; set; } = "IN";
        public int Quantity { get; set; }
        public DateTime MovementDate { get; set; } = DateTime.Now;
        public string Comment { get; set; } = "";
        public override string GetDescription() => $"{MovementType}: {Quantity} шт.";
    }
}
