using System;
using System.Collections.Generic;
using System.Linq;
using PurchaseLibrary;

namespace ShoesShop
{
    // Сервис расчёта закупок: связывает библиотеку PurchaseLibrary
    // с базой данных (таблицы Product, Category, Supplier).
    public static class PurchaseService
    {
        // Характеристики категории: базовый процент страхового запаса.
        // Обувь хрупкая: закладываем потери на пары и коробки.
        private const decimal DefaultCategoryReserve = 5m;

        // Потери при транспортировке в процентах, зависят от поставщика.
        // По умолчанию для всех поставщиков базы данных.
        private const decimal DefaultSupplierLoss = 3m;

        // Единиц товара в одной упаковке. Для обуви коробка = 1 пара,
        // но мелкие товары (аксессуары) поставляются по 10 штук.
        private const int AccessoriesUnitsPerPack = 10;
        private const string AccessoriesCategoryName = "Аксессуары";

        public static ProductInfo GetProductInfo(Product product)
        {
            ProductInfo info = new ProductInfo();
            info.ProductID = product.ProductID;
            info.ProductName = product.ProductName;
            info.Article = product.Article;
            info.StockQuantity = product.StockQuantity;
            info.CategoryName = product.Category != null ? product.Category.CategoryName : "";
            info.SupplierName = product.Supplier != null ? product.Supplier.SupplierName : "";
            info.CategoryReservePercent = DefaultCategoryReserve;
            info.SupplierLossPercent = DefaultSupplierLoss;
            info.UnitsPerPack = info.CategoryName == AccessoriesCategoryName
                ? AccessoriesUnitsPerPack : 1;
            return info;
        }

        public static PurchaseResult Calculate(Product product, int count)
        {
            PurchaseCalculator calculator = new PurchaseCalculator();
            return calculator.Calculate(GetProductInfo(product), count);
        }
    }
}
