using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;
using PurchaseLibrary;

namespace ShoesShop
{
    public partial class PurchaseWindow : Window
    {
        public PurchaseWindow()
        {
            InitializeComponent();
            List<Product> products = Core.Context.Product
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .OrderBy(p => p.ProductID)
                .ToList();
            // Псевдоним для отображения: собранный текст вместо сложной привязки
            ProductComboBox.ItemsSource = products
                .Select(p => new ProductView(p))
                .ToList();
        }

        private void CalcButton_Click(object sender, RoutedEventArgs e)
        {
            ProductView selected = ProductComboBox.SelectedItem as ProductView;
            if (selected == null)
            {
                MessageBox.Show("Выберите товар из списка перед расчётом.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            int count;
            if (!int.TryParse(CountTextBox.Text.Trim(), out count) || count <= 0)
            {
                MessageBox.Show("Введите целое положительное количество продукции " +
                    "для комплектации, например 50.", "Проверка данных",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Расчёт через подключённую библиотеку PurchaseLibrary.dll
                PurchaseResult result = PurchaseService.Calculate(selected.Product, count);
                ResultTextBlock.Text = string.Format(
                    "Товар: {0} ({1}), поставщик: {2}\n" +
                    "Потребность с учётом страхового запаса {3}%: {4} шт.\n" +
                    "К закупке: {5} уп. ({6} шт.), излишек: {7} шт.",
                    selected.Product.ProductName,
                    selected.Product.Article,
                    selected.Product.Supplier != null ? selected.Product.Supplier.SupplierName : "",
                    result.ReservePercent,
                    result.RequiredUnits,
                    result.PacksToPurchase,
                    result.TotalUnits,
                    result.SurplusUnits);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось выполнить расчёт закупки.\n\n" +
                    "Техническая информация: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class ProductView
    {
        public Product Product { get; set; }
        public string DisplayTitle { get; set; }

        public ProductView(Product product)
        {
            Product = product;
            DisplayTitle = product.ProductName + " (" + product.Article + ")";
        }
    }
}
