using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ShoesShop
{
    public partial class ProductEditorWindow : Window
    {
        private readonly Product product;
        private readonly bool isNew;
        private readonly string oldPhotoPath;
        private string selectedImagePath;

        public ProductEditorWindow(Product selectedProduct)
        {
            InitializeComponent();
            isNew = selectedProduct == null;
            product = isNew ? new Product() : selectedProduct;
            oldPhotoPath = product.Photo;
            Title = isNew ? "Добавление товара — ShoesShop" : "Редактирование товара — ShoesShop";
            FormTitleText.Text = isNew ? "Добавление нового товара" : "Редактирование товара";

            LoadReferenceData();
            FillFields();
        }

        private void LoadReferenceData()
        {
            CategoryComboBox.ItemsSource = Core.Context.Category.OrderBy(x => x.CategoryName).ToList();
            ManufacturerComboBox.ItemsSource = Core.Context.Manufacturer.OrderBy(x => x.ManufacturerName).ToList();
            SupplierComboBox.ItemsSource = Core.Context.Supplier.OrderBy(x => x.SupplierName).ToList();
            UnitComboBox.ItemsSource = Core.Context.Unit.OrderBy(x => x.UnitName).ToList();
        }

        private void FillFields()
        {
            if (!isNew)
            {
                IdTextBox.Text = product.ProductID.ToString(CultureInfo.CurrentCulture);
                IdLabelTextBlock.Visibility = Visibility.Visible;
                IdTextBox.Visibility = Visibility.Visible;
                ArticleTextBox.Text = product.Article;
                ProductNameTextBox.Text = product.ProductName;
                DescriptionTextBox.Text = product.Description;
                CategoryComboBox.SelectedValue = product.CategoryID;
                ManufacturerComboBox.SelectedValue = product.ManufacturerID;
                SupplierComboBox.SelectedValue = product.SupplierID;
                UnitComboBox.SelectedValue = product.UnitID;
                PriceTextBox.Text = product.Price.ToString("0.00", CultureInfo.CurrentCulture);
                StockTextBox.Text = product.StockQuantity.ToString(CultureInfo.CurrentCulture);
                DiscountTextBox.Text = product.DiscountPercent.ToString(CultureInfo.CurrentCulture);
                PhotoPreview.Source = product.PhotoImage;
            }
            else
            {
                IdLabelTextBlock.Visibility = Visibility.Collapsed;
                IdTextBox.Visibility = Visibility.Collapsed;
                DiscountTextBox.Text = "0";
                StockTextBox.Text = "0";
                PriceTextBox.Text = "0,00";
                PhotoPreview.Source = new Product().PhotoImage;
                if (CategoryComboBox.Items.Count > 0) CategoryComboBox.SelectedIndex = 0;
                if (ManufacturerComboBox.Items.Count > 0) ManufacturerComboBox.SelectedIndex = 0;
                if (SupplierComboBox.Items.Count > 0) SupplierComboBox.SelectedIndex = 0;
                if (UnitComboBox.Items.Count > 0) UnitComboBox.SelectedIndex = 0;
            }
        }

        private void ChoosePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Выберите изображение товара";
            dialog.Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";
            dialog.Multiselect = false;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    BitmapImage preview = new BitmapImage();
                    preview.BeginInit();
                    preview.UriSource = new Uri(dialog.FileName, UriKind.Absolute);
                    preview.CacheOption = BitmapCacheOption.OnLoad;
                    preview.DecodePixelWidth = 300;
                    preview.EndInit();
                    preview.Freeze();
                    PhotoPreview.Source = preview;
                    selectedImagePath = dialog.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось открыть выбранное изображение. Выберите файл JPG или PNG, который не повреждён.\n\n" +
                        ex.Message, "Ошибка изображения", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string article = ArticleTextBox.Text.Trim().ToUpperInvariant();
            string productName = ProductNameTextBox.Text.Trim();
            decimal price;
            int stock;
            int discount;

            if (article.Length != 6)
            {
                ShowValidation("Артикул должен состоять ровно из 6 символов.", ArticleTextBox);
                return;
            }
            if (string.IsNullOrWhiteSpace(productName))
            {
                ShowValidation("Укажите наименование товара.", ProductNameTextBox);
                return;
            }
            if (CategoryComboBox.SelectedValue == null || ManufacturerComboBox.SelectedValue == null ||
                SupplierComboBox.SelectedValue == null || UnitComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите категорию, производителя, поставщика и единицу измерения.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!TryParseDecimal(PriceTextBox.Text, out price) || price < 0 || price != decimal.Round(price, 2))
            {
                ShowValidation("Цена должна быть неотрицательным числом не более чем с двумя знаками после запятой, например 1250,50.", PriceTextBox);
                return;
            }
            if (!int.TryParse(StockTextBox.Text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out stock) || stock < 0)
            {
                ShowValidation("Количество на складе должно быть целым неотрицательным числом.", StockTextBox);
                return;
            }
            if (!int.TryParse(DiscountTextBox.Text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out discount) ||
                discount < 0 || discount > 100)
            {
                ShowValidation("Скидка должна быть целым числом от 0 до 100.", DiscountTextBox);
                return;
            }

            string newPhotoPath = null;
            bool saved = false;
            try
            {
                bool duplicateArticle = Core.Context.Product.Any(p => p.Article == article &&
                    (isNew || p.ProductID != product.ProductID));
                if (duplicateArticle)
                {
                    ShowValidation("Товар с таким артикулом уже существует. Укажите другой артикул.", ArticleTextBox);
                    return;
                }

                if (!string.IsNullOrWhiteSpace(selectedImagePath))
                {
                    newPhotoPath = SaveResizedPhoto(selectedImagePath);
                }

                product.Article = article;
                product.ProductName = productName;
                product.Description = DescriptionTextBox.Text.Trim();
                product.CategoryID = Convert.ToInt32(CategoryComboBox.SelectedValue, CultureInfo.InvariantCulture);
                product.ManufacturerID = Convert.ToInt32(ManufacturerComboBox.SelectedValue, CultureInfo.InvariantCulture);
                product.SupplierID = Convert.ToInt32(SupplierComboBox.SelectedValue, CultureInfo.InvariantCulture);
                product.UnitID = Convert.ToInt16(UnitComboBox.SelectedValue, CultureInfo.InvariantCulture);
                product.Price = price;
                product.StockQuantity = stock;
                product.DiscountPercent = (byte)discount;

                if (!string.IsNullOrWhiteSpace(newPhotoPath))
                {
                    product.Photo = newPhotoPath;
                }

                if (isNew)
                {
                    Core.Context.Product.Add(product);
                }

                Core.Context.SaveChanges();
                saved = true;

                if (!string.IsNullOrWhiteSpace(newPhotoPath) &&
                    !string.Equals(oldPhotoPath, newPhotoPath, StringComparison.OrdinalIgnoreCase))
                {
                    ProductsWindow.DeleteUploadedPhoto(oldPhotoPath);
                }

                MessageBox.Show(isNew ? "Товар успешно добавлен." : "Изменения товара сохранены.",
                    "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                if (!saved && !string.IsNullOrWhiteSpace(newPhotoPath))
                {
                    ProductsWindow.DeleteUploadedPhoto(newPhotoPath);
                }
                MessageBox.Show("Не удалось сохранить товар. Проверьте введённые данные и доступность базы данных.\n\n" +
                    "Подробности: " + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static bool TryParseDecimal(string value, out decimal result)
        {
            return decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.GetCultureInfo("ru-RU"), out result) ||
                   decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out result);
        }

        private void ShowValidation(string message, System.Windows.Controls.Control control)
        {
            MessageBox.Show(message, "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            control.Focus();
        }

        private static string SaveResizedPhoto(string sourcePath)
        {
            string imagesDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            Directory.CreateDirectory(imagesDirectory);
            string fileName = Guid.NewGuid().ToString("N") + ".jpg";
            string destination = Path.Combine(imagesDirectory, fileName);

            using (FileStream input = File.OpenRead(sourcePath))
            {
                BitmapDecoder decoder = BitmapDecoder.Create(input, BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad);
                BitmapSource source = decoder.Frames[0];
                double scale = Math.Min(1.0, Math.Min(300.0 / source.PixelWidth, 200.0 / source.PixelHeight));
                BitmapSource output = source;
                if (scale < 1.0)
                {
                    output = new TransformedBitmap(source, new System.Windows.Media.ScaleTransform(scale, scale));
                }

                JpegBitmapEncoder encoder = new JpegBitmapEncoder();
                encoder.QualityLevel = 90;
                encoder.Frames.Add(BitmapFrame.Create(output));
                using (FileStream file = File.Create(destination))
                {
                    encoder.Save(file);
                }
            }

            return Path.Combine("Images", fileName);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
