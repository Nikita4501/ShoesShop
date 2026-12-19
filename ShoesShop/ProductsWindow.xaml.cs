using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ShoesShop
{
    public partial class ProductsWindow : Window
    {
        private readonly User currentUser;
        private List<Product> allProducts = new List<Product>();
        private ProductEditorWindow productEditorWindow;

        private bool IsAdministrator
        {
            get { return currentUser != null && currentUser.RoleID == 1; }
        }

        private bool CanManageCatalog
        {
            get { return currentUser != null && (currentUser.RoleID == 1 || currentUser.RoleID == 2); }
        }

        public ProductsWindow(User user)
        {
            InitializeComponent();
            currentUser = user;
            UpdateUserInfo();
            ConfigurePermissions();
            try
            {
                LoadProducts();
                LoadSuppliers();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить каталог. Проверьте подключение к базе данных и наличие таблиц товаров и справочников.\n\n" +
                    "Подробности: " + ex.Message,
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateUserInfo()
        {
            if (currentUser == null)
            {
                RoleText.Text = "Режим просмотра";
                UserNameText.Text = "Гость";
                Title = "Список товаров — Гость — ShoesShop";
                return;
            }

            string fullName = (currentUser.Surname + " " + currentUser.Name + " " + currentUser.Patronymic).Trim();
            UserNameText.Text = fullName;
            RoleText.Text = currentUser.Role != null ? currentUser.Role.RoleName : "Пользователь";
            Title = "Список товаров — " + RoleText.Text + " — ShoesShop";
        }

        private void ConfigurePermissions()
        {
            Visibility managementVisibility = CanManageCatalog ? Visibility.Visible : Visibility.Collapsed;
            FilterPanel.Visibility = managementVisibility;
            OrdersButton.Visibility = CanManageCatalog ? Visibility.Visible : Visibility.Collapsed;
            PurchaseButton.Visibility = IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
            AddProductButton.Visibility = IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
            EditProductButton.Visibility = IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
            DeleteProductButton.Visibility = IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadProducts()
        {
            allProducts = Core.Context.Product
                .Include("Category")
                .Include("Manufacturer")
                .Include("Supplier")
                .Include("Unit")
                .OrderBy(p => p.ProductID)
                .ToList();
        }

        private void LoadSuppliers()
        {
            List<SupplierFilterOption> options = new List<SupplierFilterOption>();
            options.Add(new SupplierFilterOption { SupplierID = 0, DisplayName = "Все поставщики" });
            options.AddRange(Core.Context.Supplier
                .OrderBy(s => s.SupplierName)
                .Select(s => new SupplierFilterOption { SupplierID = s.SupplierID, DisplayName = s.SupplierName })
                .ToList());
            SupplierComboBox.ItemsSource = options;
            SupplierComboBox.SelectedIndex = 0;
        }

        private void ApplyFilter()
        {
            IEnumerable<Product> query = allProducts;
            if (CanManageCatalog)
            {
                string search = SearchTextBox.Text.Trim();
                if (search.Length > 0)
                {
                    query = query.Where(p =>
                        ContainsText(p.Article, search) ||
                        ContainsText(p.Photo, search) ||
                        ContainsText(p.ProductName, search) ||
                        ContainsText(p.Description, search) ||
                        ContainsText(p.Category != null ? p.Category.CategoryName : null, search) ||
                        ContainsText(p.Manufacturer != null ? p.Manufacturer.ManufacturerName : null, search) ||
                        ContainsText(p.Supplier != null ? p.Supplier.SupplierName : null, search) ||
                        ContainsText(p.Unit != null ? p.Unit.UnitName : null, search));
                }

                SupplierFilterOption supplier = SupplierComboBox.SelectedItem as SupplierFilterOption;
                if (supplier != null && supplier.SupplierID > 0)
                {
                    query = query.Where(p => p.SupplierID == supplier.SupplierID);
                }

                ComboBoxItem sortItem = StockSortComboBox.SelectedItem as ComboBoxItem;
                string sortMode = sortItem != null ? Convert.ToString(sortItem.Tag) : "None";
                if (sortMode == "Ascending")
                {
                    query = query.OrderBy(p => p.StockQuantity).ThenBy(p => p.ProductName);
                }
                else if (sortMode == "Descending")
                {
                    query = query.OrderByDescending(p => p.StockQuantity).ThenBy(p => p.ProductName);
                }
            }

            List<Product> result = query.ToList();
            ProductsList.ItemsSource = result;
            ProductsCountText.Text = "Показано товаров: " + result.Count + " из " + allProducts.Count;
        }

        private static bool ContainsText(string source, string search)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded)
            {
                ApplyFilter();
            }
        }

        private void OnFilterSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded)
            {
                ApplyFilter();
            }
        }

        private void ProductsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (IsAdministrator)
            {
                OpenProductEditor(ProductsList.SelectedItem as Product);
            }
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            OpenProductEditor(null);
        }

        private void EditProductButton_Click(object sender, RoutedEventArgs e)
        {
            Product selected = ProductsList.SelectedItem as Product;
            if (selected == null)
            {
                MessageBox.Show("Выберите товар в списке или дважды щёлкните по его карточке.",
                    "Товар не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            OpenProductEditor(selected);
        }

        private void OpenProductEditor(Product product)
        {
            if (!IsAdministrator)
            {
                MessageBox.Show("Добавлять и изменять товары может только администратор.",
                    "Недостаточно прав", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (productEditorWindow != null)
            {
                productEditorWindow.Activate();
                return;
            }

            productEditorWindow = new ProductEditorWindow(product);
            productEditorWindow.Owner = this;
            productEditorWindow.Closed += ProductEditorWindow_Closed;
            productEditorWindow.ShowDialog();
        }

        private void ProductEditorWindow_Closed(object sender, EventArgs e)
        {
            productEditorWindow = null;
            try
            {
                Core.RefreshContext();
                LoadProducts();
                LoadSuppliers();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось обновить список товаров. Обновите окно и проверьте базу данных.\n\n" + ex.Message,
                    "Ошибка обновления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdministrator)
            {
                MessageBox.Show("Удалять товары может только администратор.",
                    "Недостаточно прав", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Product selected = ProductsList.SelectedItem as Product;
            if (selected == null)
            {
                MessageBox.Show("Сначала выберите товар, который требуется удалить.",
                    "Товар не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                bool usedInOrder = Core.Context.OrderItem.Any(item => item.ProductID == selected.ProductID);
                if (usedInOrder)
                {
                    MessageBox.Show(
                        "Товар «" + selected.ProductName + "» нельзя удалить: он присутствует в одном или нескольких заказах. " +
                        "Сначала завершите работу с соответствующими заказами.",
                        "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult answer = MessageBox.Show(
                    "Удалить товар «" + selected.ProductName + "» (" + selected.Article + ")?\nЭто действие нельзя отменить.",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (answer != MessageBoxResult.Yes)
                {
                    return;
                }

                string oldPhoto = selected.Photo;
                Core.Context.Product.Remove(selected);
                Core.Context.SaveChanges();
                DeleteUploadedPhoto(oldPhoto);
                Core.RefreshContext();
                LoadProducts();
                LoadSuppliers();
                ApplyFilter();
                MessageBox.Show("Товар успешно удалён.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось удалить товар. Проверьте, не связан ли он с другими данными, и повторите попытку.\n\n" +
                    "Подробности: " + ex.Message,
                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        internal static void DeleteUploadedPhoto(string photoPath)
        {
            if (string.IsNullOrWhiteSpace(photoPath))
            {
                return;
            }

            try
            {
                string normalized = photoPath.Replace('/', Path.DirectorySeparatorChar)
                                              .Replace('\\', Path.DirectorySeparatorChar);
                string imagesFolder = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images"));
                string fullPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, normalized));
                if (fullPath.StartsWith(imagesFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                    File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch
            {
                // Удаление файла не должно отменять уже сохранённое изменение записи в БД.
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CanManageCatalog)
            {
                MessageBox.Show("Просматривать заказы могут только менеджер и администратор.",
                    "Недостаточно прав", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            OrdersWindow window = new OrdersWindow(currentUser);
            window.Owner = this;
            window.ShowDialog();
            try
            {
                // Окно заказов могло обновить контекст БД, поэтому перечитываем каталог после возврата.
                LoadProducts();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось обновить каталог после закрытия заказов.\n\n" + ex.Message,
                    "Ошибка обновления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PurchaseButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                PurchaseWindow window = new PurchaseWindow();
                window.Owner = this;
                window.ShowDialog();
                LoadProducts();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть форму расчёта закупки.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnExitClick(object sender, RoutedEventArgs e)
        {
            MainWindow loginWindow = new MainWindow();
            loginWindow.Show();
            Close();
        }
    }

    public class SupplierFilterOption
    {
        public int SupplierID { get; set; }
        public string DisplayName { get; set; }
    }
}
