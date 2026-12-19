using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;

namespace ShoesShop
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LoginTextBox.Focus();
        }

        private void OnLoginClick(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                ErrorText.Text = "Заполните оба поля: логин и пароль.";
                return;
            }

            try
            {
                User user = Core.Context.User
                    .Include("Role")
                    .FirstOrDefault(u => u.Login == login && u.Password == password);

                if (user == null)
                {
                    ErrorText.Text = "Пользователь с таким логином и паролем не найден. Проверьте введённые данные.";
                    PasswordBox.Clear();
                    PasswordBox.Focus();
                    return;
                }

                OpenProducts(user);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось выполнить вход. Проверьте, что база данных ShoesShop запущена и строка подключения указана верно.\n\n" +
                    "Подробности: " + ex.Message,
                    "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnGuestClick(object sender, RoutedEventArgs e)
        {
            OpenProducts(null);
        }

        private void OpenProducts(User user)
        {
            ProductsWindow productsWindow = new ProductsWindow(user);
            productsWindow.Show();
            Close();
        }
    }
}
