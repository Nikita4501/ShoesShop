using System;
using System.Windows;
using System.Windows.Threading;

namespace ShoesShop
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += OnDispatcherUnhandledException;
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                "Произошла непредвиденная ошибка. Проверьте подключение к базе данных и повторите действие.\n\n" +
                "Подробности: " + e.Exception.Message,
                "Ошибка приложения", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
