using System;
using WinFormsApp3.Models;

namespace WinFormsApp3.Services
{
    public static class Algorithms
    {
        public static int GetTotalQuantity(Book[] books)
        {
            int sum = 0;
            foreach (var b in books)
                sum += b.Quantity;
            return sum;
        }

        public static decimal GetTotalWarehouseValue(Book[] books)
        {
            decimal total = 0;
            for (int i = 0; i < books.Length; i++)
                total += books[i].Price * books[i].Quantity;
            return total;
        }

        public static Book? FindMostExpensiveBook(Book[] books)
        {
            if (books.Length == 0) return null;
            Book max = books[0];
            for (int i = 1; i < books.Length; i++)
            {
                if (books[i].Price > max.Price)
                    max = books[i];
            }
            return max;
        }

        public static Book[] SortByPriceBubble(Book[] books)
        {
            Book[] arr = (Book[])books.Clone();
            int n = arr.Length;
            for (int i = 0; i < n - 1; i++)
            {
                for (int j = 0; j < n - 1 - i; j++)
                {
                    if (arr[j].Price > arr[j + 1].Price)
                    {
                        (arr[j], arr[j + 1]) = (arr[j + 1], arr[j]);
                    }
                }
            }
            return arr;
        }

        public static Book? LinearSearchByIsbn(Book[] books, string isbn)
        {
            for (int i = 0; i < books.Length; i++)
            {
                if (string.Equals(books[i].Isbn, isbn.Trim(), StringComparison.OrdinalIgnoreCase))
                    return books[i];
            }
            return null;
        }
    }
}
