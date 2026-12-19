using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShoesShop
{
    public partial class Product
    {
        public bool HasDiscount
        {
            get { return DiscountPercent > 0; }
        }

        public bool HasBigDiscount
        {
            get { return DiscountPercent > 15; }
        }

        public bool IsOutOfStock
        {
            get { return StockQuantity <= 0; }
        }

        public decimal PriceWithDiscount
        {
            get
            {
                decimal discountAmount = Price * DiscountPercent / 100m;
                return Math.Round(Price - discountAmount, 2);
            }
        }

        // При отсутствии файла загружается ресурс-заглушка.
        public ImageSource PhotoImage
        {
            get
            {
                string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
                if (!string.IsNullOrWhiteSpace(Photo))
                {
                    string normalized = Photo.Replace('/', Path.DirectorySeparatorChar)
                                             .Replace('\\', Path.DirectorySeparatorChar);
                    string[] candidates = new string[]
                    {
                        Path.IsPathRooted(normalized) ? normalized : Path.Combine(baseDirectory, normalized),
                        Path.Combine(baseDirectory, "Resources", "Photos", Path.GetFileName(normalized)),
                        Path.Combine(baseDirectory, "Images", Path.GetFileName(normalized))
                    };

                    foreach (string candidate in candidates)
                    {
                        if (File.Exists(candidate))
                        {
                            try
                            {
                                return LoadBitmap(candidate);
                            }
                            catch
                            {
                                // Повреждённое изображение заменяется заглушкой, каталог остаётся доступен.
                            }
                        }

                        string extension = Path.GetExtension(candidate);
                        string otherExtension = string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase)
                            ? ".jpg" : ".png";
                        string alternate = Path.ChangeExtension(candidate, otherExtension);
                        if (File.Exists(alternate))
                        {
                            try
                            {
                                return LoadBitmap(alternate);
                            }
                            catch
                            {
                                // Не используем повреждённый файл.
                            }
                        }
                    }

                    // Штатные фотографии включены в сборку как WPF Resource, а не копируются в bin.
                    // В БД встречаются имена *.jpg, хотя часть вложенных ресурсов физически сохранена в *.png.
                    string resourceFileName = Path.GetFileName(normalized);
                    string alternateResourceName = string.Equals(Path.GetExtension(resourceFileName), ".png", StringComparison.OrdinalIgnoreCase)
                        ? Path.ChangeExtension(resourceFileName, ".jpg")
                        : Path.ChangeExtension(resourceFileName, ".png");
                    string[] resourceNames = new string[] { resourceFileName, alternateResourceName };
                    foreach (string resourceName in resourceNames)
                    {
                        try
                        {
                            return LoadPackBitmap(resourceName);
                        }
                        catch
                        {
                            // При отсутствии ресурса ниже будет показана стандартная заглушка.
                        }
                    }
                }

                try
                {
                    BitmapImage placeholder = new BitmapImage();
                    placeholder.BeginInit();
                    placeholder.UriSource = new Uri("pack://application:,,,/Resources/picture.png", UriKind.Absolute);
                    placeholder.CacheOption = BitmapCacheOption.OnLoad;
                    placeholder.EndInit();
                    placeholder.Freeze();
                    return placeholder;
                }
                catch
                {
                    return null;
                }
            }
        }

        private static BitmapImage LoadBitmap(string path)
        {
            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 300;
            image.EndInit();
            image.Freeze();
            return image;
        }

        private static BitmapImage LoadPackBitmap(string resourceFileName)
        {
            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(
                "pack://application:,,,/Resources/Photos/" + Uri.EscapeDataString(resourceFileName),
                UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 300;
            image.EndInit();
            image.Freeze();
            return image;
        }
    }
}
