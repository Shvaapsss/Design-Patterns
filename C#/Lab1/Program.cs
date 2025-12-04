using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace DomainModelExample
{
    public enum ProductCategory
    {
        Electronics,
        Books,
        Food,
        Clothing
    }

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public float Price { get; set; }
        public ProductCategory Category { get; set; }
        public string Description { get; set; } = string.Empty;
    }

    [Flags]
    public enum ProductFields
    {
        None = 0,
        Id = 1 << 0,
        Name = 1 << 1,
        Price = 1 << 2,
        Category = 1 << 3,
        Description = 1 << 4
    }

    public sealed class ProductFieldEqualityComparer : IEqualityComparer<Product>
    {
        private readonly ProductFields _mask;

        public ProductFieldEqualityComparer(ProductFields mask)
        {
            _mask = mask;
        }

        public bool Equals(Product? x, Product? y)
        {
            if (x is null || y is null) return false;

            if (_mask.HasFlag(ProductFields.Id) && x.Id != y.Id) return false;
            if (_mask.HasFlag(ProductFields.Name) && x.Name != y.Name) return false;
            if (_mask.HasFlag(ProductFields.Price) && x.Price != y.Price) return false;
            if (_mask.HasFlag(ProductFields.Category) && x.Category != y.Category) return false;
            if (_mask.HasFlag(ProductFields.Description) && x.Description != y.Description) return false;

            return true;
        }

        public int GetHashCode([DisallowNull] Product obj)
        {
            int hash = 17;
            if (_mask.HasFlag(ProductFields.Id)) hash = hash * 23 + obj.Id.GetHashCode();
            if (_mask.HasFlag(ProductFields.Name)) hash = hash * 23 + obj.Name.GetHashCode();
            if (_mask.HasFlag(ProductFields.Price)) hash = hash * 23 + obj.Price.GetHashCode();
            if (_mask.HasFlag(ProductFields.Category)) hash = hash * 23 + obj.Category.GetHashCode();
            if (_mask.HasFlag(ProductFields.Description)) hash = hash * 23 + obj.Description.GetHashCode();
            return hash;
        }
    }

    public class ProductDatabase
    {
        private List<Product> _products = new List<Product>();

        public void Add(Product product)
        {
            _products.Add(product);
        }

        public List<Product> FindByName(string name)
        {
            return _products
                .Where(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public void MergeByMask(ProductFields compareMask)
        {
            var grouped = _products
                .GroupBy(p => p, new ProductFieldEqualityComparer(compareMask))
                .Select(g => g.First())
                .ToList();

            _products = grouped;
        }

        public void CopyFieldsToMatching(Product source, ProductFields compareMask, ProductFields copyMask)
        {
            foreach (var p in _products)
            {
                if (AreEqualByMask(p, source, compareMask))
                {
                    CopyFields(p, source, copyMask);
                }
            }
        }

        public static void PrintWithMask(Product product, ProductFields mask)
        {
            Console.WriteLine("--- Product ---");
            if (mask.HasFlag(ProductFields.Id)) Console.WriteLine($"Id: {product.Id}");
            if (mask.HasFlag(ProductFields.Name) && !string.IsNullOrEmpty(product.Name)) Console.WriteLine($"Name: {product.Name}");
            if (mask.HasFlag(ProductFields.Price)) Console.WriteLine($"Price: {product.Price}");
            if (mask.HasFlag(ProductFields.Category)) Console.WriteLine($"Category: {product.Category}");
            if (mask.HasFlag(ProductFields.Description) && !string.IsNullOrEmpty(product.Description)) Console.WriteLine($"Description: {product.Description}");
        }

        private bool AreEqualByMask(Product a, Product b, ProductFields mask)
        {
            if (mask.HasFlag(ProductFields.Id) && a.Id != b.Id) return false;
            if (mask.HasFlag(ProductFields.Name) && a.Name != b.Name) return false;
            if (mask.HasFlag(ProductFields.Price) && a.Price != b.Price) return false;
            if (mask.HasFlag(ProductFields.Category) && a.Category != b.Category) return false;
            if (mask.HasFlag(ProductFields.Description) && a.Description != b.Description) return false;
            return true;
        }

        private void CopyFields(Product target, Product source, ProductFields mask)
        {
            if (mask.HasFlag(ProductFields.Id)) target.Id = source.Id;
            if (mask.HasFlag(ProductFields.Name)) target.Name = source.Name;
            if (mask.HasFlag(ProductFields.Price)) target.Price = source.Price;
            if (mask.HasFlag(ProductFields.Category)) target.Category = source.Category;
            if (mask.HasFlag(ProductFields.Description)) target.Description = source.Description;
        }
    }

    class Program
    {
        static void Main()
        {
            var db = new ProductDatabase();

            // Добавляем продукты
            db.Add(new Product { Id = 1, Name = "Phone", Price = 599.99f, Category = ProductCategory.Electronics, Description = "Smartphone" });
            db.Add(new Product { Id = 2, Name = "Book", Price = 19.99f, Category = ProductCategory.Books, Description = "Novel" });
            db.Add(new Product { Id = 3, Name = "Phone", Price = 599.99f, Category = ProductCategory.Electronics, Description = "Duplicate" });

            Console.WriteLine("=== До merge ===");
            foreach (var p in db.FindByName("Phone"))
                ProductDatabase.PrintWithMask(p, ProductFields.Name | ProductFields.Price | ProductFields.Category);

            // MERGE по маске (Name + Price)
            db.MergeByMask(ProductFields.Name | ProductFields.Price);

            Console.WriteLine("\n=== После merge ===");
            foreach (var p in db.FindByName("Phone"))
                ProductDatabase.PrintWithMask(p, ProductFields.Name | ProductFields.Price | ProductFields.Category);

            // Копирование Description от нового объекта
            var newInfo = new Product { Name = "Phone", Price = 599.99f, Category = ProductCategory.Electronics, Description = "UPDATED INFO" };
            db.CopyFieldsToMatching(newInfo, ProductFields.Name | ProductFields.Price | ProductFields.Category, ProductFields.Description);

            Console.WriteLine("\n=== После копирования Description ===");
            foreach (var p in db.FindByName("Phone"))
                ProductDatabase.PrintWithMask(p, ProductFields.Name | ProductFields.Description | ProductFields.Price | ProductFields.Category);
        }
    }
}
