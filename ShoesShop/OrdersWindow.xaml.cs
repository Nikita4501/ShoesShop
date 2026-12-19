using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace ShoesShop
{
    public partial class OrdersWindow : Window
    {
        private readonly User currentUser;
        private OrderEditorWindow orderEditorWindow;

        private bool IsAdministrator
        {
            get { return currentUser != null && currentUser.RoleID == 1; }
        }

        public OrdersWindow(User user)
        {
            InitializeComponent();
            currentUser = user;
            if (currentUser == null || (currentUser.RoleID != 1 && currentUser.RoleID != 2))
            {
                MessageBox.Show("Просматривать заказы могут только менеджер и администратор.",
                    "Недостаточно прав", MessageBoxButton.OK, MessageBoxImage.Warning);
                Close();
                return;
            }

            RoleText.Text = currentUser.Role != null ? currentUser.Role.RoleName : "Пользователь";
            UserNameText.Text = (currentUser.Surname + " " + currentUser.Name + " " + currentUser.Patronymic).Trim();
            Title = "Заказы — " + RoleText.Text + " — ShoesShop";
            Visibility adminVisibility = IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
            AddOrderButton.Visibility = adminVisibility;
            EditOrderButton.Visibility = adminVisibility;
            DeleteOrderButton.Visibility = adminVisibility;
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                List<Order> orders = Core.Context.Order
                    .Include("OrderStatus")
                    .Include("PickupPoint")
                    .Include("User")
                    .OrderByDescending(o => o.OrderDate)
                    .ThenBy(o => o.ReceiveCode)
                    .ToList();

                List<OrderListItem> viewItems = orders.Select(o => new OrderListItem(o)).ToList();
                OrdersList.ItemsSource = viewItems;
                OrdersCountText.Text = "Заказов: " + viewItems.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить заказы. Проверьте подключение к базе данных.\n\n" + ex.Message,
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OpenOrderEditor(null);
        }

        private void EditOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OrderListItem selected = OrdersList.SelectedItem as OrderListItem;
            if (selected == null)
            {
                MessageBox.Show("Выберите заказ в списке или дважды щёлкните по его карточке.",
                    "Заказ не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            OpenOrderEditor(selected.Order);
        }

        private void OrdersList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (IsAdministrator)
            {
                OrderListItem selected = OrdersList.SelectedItem as OrderListItem;
                if (selected != null)
                {
                    OpenOrderEditor(selected.Order);
                }
            }
        }

        private void OpenOrderEditor(Order order)
        {
            if (!IsAdministrator)
            {
                MessageBox.Show("Добавлять и редактировать заказы может только администратор.",
                    "Недостаточно прав", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (orderEditorWindow != null)
            {
                orderEditorWindow.Activate();
                return;
            }

            orderEditorWindow = new OrderEditorWindow(order);
            orderEditorWindow.Owner = this;
            orderEditorWindow.Closed += OrderEditorWindow_Closed;
            orderEditorWindow.ShowDialog();
        }

        private void OrderEditorWindow_Closed(object sender, EventArgs e)
        {
            orderEditorWindow = null;
            try
            {
                Core.RefreshContext();
                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось обновить список заказов.\n\n" + ex.Message,
                    "Ошибка обновления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdministrator)
            {
                MessageBox.Show("Удалять заказы может только администратор.",
                    "Недостаточно прав", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            OrderListItem selected = OrdersList.SelectedItem as OrderListItem;
            if (selected == null)
            {
                MessageBox.Show("Сначала выберите заказ, который требуется удалить.",
                    "Заказ не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                "Удалить заказ №" + selected.Order.ReceiveCode + "? Все позиции этого заказа также будут удалены.\nЭто действие нельзя отменить.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                Order order = Core.Context.Order
                    .Include("OrderItem")
                    .FirstOrDefault(o => o.OrderID == selected.Order.OrderID);
                if (order == null)
                {
                    MessageBox.Show("Заказ уже отсутствует в базе данных. Список будет обновлён.",
                        "Заказ не найден", MessageBoxButton.OK, MessageBoxImage.Information);
                    Core.RefreshContext();
                    LoadOrders();
                    return;
                }

                foreach (OrderItem item in order.OrderItem.ToList())
                {
                    Core.Context.OrderItem.Remove(item);
                }
                Core.Context.Order.Remove(order);
                Core.Context.SaveChanges();
                Core.RefreshContext();
                LoadOrders();
                MessageBox.Show("Заказ успешно удалён.", "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить заказ. Проверьте связанные данные и повторите попытку.\n\n" +
                    ex.Message, "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class OrderListItem
    {
        public Order Order { get; private set; }
        public string ArticleText { get; private set; }
        public string StatusText { get; private set; }
        public string PickupPointText { get; private set; }
        public string ClientText { get; private set; }
        public string OrderDateText { get; private set; }
        public string DeliveryDateText { get; private set; }

        public OrderListItem(Order order)
        {
            Order = order;
            ArticleText = "Артикул заказа: " + order.ReceiveCode;
            StatusText = "Статус заказа: " + (order.OrderStatus != null ? order.OrderStatus.OrderStatusName : "не указан");
            PickupPointText = "Адрес пункта выдачи: " + (order.PickupPoint != null ? order.PickupPoint.Address : "не указан");
            ClientText = order.User == null ? "" : "Клиент: " + (order.User.Surname + " " + order.User.Name + " " + order.User.Patronymic).Trim();
            OrderDateText = "Дата заказа: " + order.OrderDate.ToString("dd.MM.yyyy");
            DeliveryDateText = order.DeliveryDate.HasValue ? order.DeliveryDate.Value.ToString("dd.MM.yyyy") : "Не назначена";
        }
    }
}
