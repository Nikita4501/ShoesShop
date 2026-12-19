using System;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace ShoesShop
{
    public partial class OrderEditorWindow : Window
    {
        private readonly Order order;
        private readonly bool isNew;

        public OrderEditorWindow(Order selectedOrder)
        {
            InitializeComponent();
            isNew = selectedOrder == null;
            order = isNew ? new Order() : selectedOrder;
            Title = isNew ? "Добавление заказа — ShoesShop" : "Редактирование заказа — ShoesShop";
            FormTitleText.Text = isNew ? "Добавление нового заказа" : "Редактирование заказа";
            LoadReferenceData();
            FillFields();
        }

        private void LoadReferenceData()
        {
            StatusComboBox.ItemsSource = Core.Context.OrderStatus.OrderBy(s => s.OrderStatusName).ToList();
            PickupPointComboBox.ItemsSource = Core.Context.PickupPoint.OrderBy(p => p.Address).ToList();
            ClientComboBox.ItemsSource = Core.Context.User
                .Where(u => u.RoleID == 3)
                .OrderBy(u => u.Surname)
                .ToList()
                .Select(u => new ClientOption
                {
                    UserID = u.UserID,
                    DisplayName = (u.Surname + " " + u.Name + " " + u.Patronymic).Trim()
                })
                .ToList();
        }

        private void FillFields()
        {
            if (isNew)
            {
                int nextReceiveCode = (Core.Context.Order.Select(o => (int?)o.ReceiveCode).Max() ?? 900) + 1;
                ArticleTextBox.Text = nextReceiveCode.ToString(CultureInfo.CurrentCulture);
                OrderDatePicker.SelectedDate = DateTime.Today;
                if (StatusComboBox.Items.Count > 0) StatusComboBox.SelectedIndex = 0;
                if (PickupPointComboBox.Items.Count > 0) PickupPointComboBox.SelectedIndex = 0;
                if (ClientComboBox.Items.Count > 0) ClientComboBox.SelectedIndex = 0;
            }
            else
            {
                ArticleTextBox.Text = order.ReceiveCode.ToString(CultureInfo.CurrentCulture);
                StatusComboBox.SelectedValue = order.OrderStatusID;
                PickupPointComboBox.SelectedValue = order.PickupPointID;
                ClientComboBox.SelectedValue = order.ClientID;
                OrderDatePicker.SelectedDate = order.OrderDate;
                DeliveryDatePicker.SelectedDate = order.DeliveryDate;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            int receiveCode;
            if (!int.TryParse(ArticleTextBox.Text.Trim(), NumberStyles.Integer,
                CultureInfo.CurrentCulture, out receiveCode) || receiveCode <= 0)
            {
                MessageBox.Show("Артикул заказа должен быть положительным целым числом.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                ArticleTextBox.Focus();
                return;
            }
            if (StatusComboBox.SelectedValue == null || PickupPointComboBox.SelectedValue == null ||
                ClientComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите статус заказа, пункт выдачи и клиента.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!OrderDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите дату заказа.", "Проверка данных",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (DeliveryDatePicker.SelectedDate.HasValue &&
                DeliveryDatePicker.SelectedDate.Value.Date < OrderDatePicker.SelectedDate.Value.Date)
            {
                MessageBox.Show("Дата доставки не может быть раньше даты заказа. Исправьте дату выдачи.",
                    "Некорректная дата", MessageBoxButton.OK, MessageBoxImage.Warning);
                DeliveryDatePicker.Focus();
                return;
            }

            try
            {
                bool duplicateCode = Core.Context.Order.Any(o => o.ReceiveCode == receiveCode &&
                    (isNew || o.OrderID != order.OrderID));
                if (duplicateCode)
                {
                    MessageBox.Show("Заказ с таким артикулом уже существует. Введите другой артикул.",
                        "Повторяющийся артикул", MessageBoxButton.OK, MessageBoxImage.Warning);
                    ArticleTextBox.Focus();
                    return;
                }

                order.ReceiveCode = receiveCode;
                order.OrderStatusID = Convert.ToInt32(StatusComboBox.SelectedValue, CultureInfo.InvariantCulture);
                order.PickupPointID = Convert.ToInt32(PickupPointComboBox.SelectedValue, CultureInfo.InvariantCulture);
                order.ClientID = Convert.ToInt32(ClientComboBox.SelectedValue, CultureInfo.InvariantCulture);
                order.OrderDate = OrderDatePicker.SelectedDate.Value.Date;
                order.DeliveryDate = DeliveryDatePicker.SelectedDate.HasValue
                    ? (DateTime?)DeliveryDatePicker.SelectedDate.Value.Date : null;

                if (isNew)
                {
                    int nextOrderId = (Core.Context.Order.Select(o => (int?)o.OrderID).Max() ?? 0) + 1;
                    order.OrderID = nextOrderId;
                    Core.Context.Order.Add(order);
                }

                Core.Context.SaveChanges();
                MessageBox.Show(isNew ? "Заказ успешно добавлен." : "Изменения заказа сохранены.",
                    "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить заказ. Проверьте данные и доступность базы данных.\n\n" +
                    ex.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class ClientOption
    {
        public int UserID { get; set; }
        public string DisplayName { get; set; }
    }
}
