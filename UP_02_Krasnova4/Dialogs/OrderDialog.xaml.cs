using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using UP_02_Krasnova4.Models;

namespace UP_02_Krasnova4.Dialogs
{
    public class OrderItemTemp
    {
        public Product Product { get; set; }
        public int Amount { get; set; }
    }

    public partial class OrderDialog : Window
    {
        private Order _currentOrder;
        private ObservableCollection<OrderItemTemp> _orderItems = new ObservableCollection<OrderItemTemp>();

        // Передаем null для создания нового заказа или объект Order для редактирования
        public OrderDialog(Order selectedOrder = null)
        {
            InitializeComponent();
            _currentOrder = selectedOrder;

            // Загружаем справочники из БД
            PvzCB.ItemsSource = Core.Context.PVZ.ToList();
            StatusCB.ItemsSource = Core.Context.Status.ToList();
            UserCB.ItemsSource = Core.Context.User.ToList();
            ProductCB.ItemsSource = Core.Context.Product.ToList();

            OrderItemsDG.ItemsSource = _orderItems;

            if (_currentOrder == null)
            {
                // РЕЖИМ СОЗДАНИЯ НОВОГО ЗАКАЗА
                Title = "Оформление нового заказа";

                int nextId = Core.Context.Order.Any() ? Core.Context.Order.Max(o => o.id) + 1 : 1;
                IdTB.Text = nextId.ToString();

                int nextCode = Core.Context.Order.Any() ? Core.Context.Order.Max(o => o.code) + 1 : 901;
                CodeTB.Text = nextCode.ToString();

                OrderDateDP.SelectedDate = DateTime.Today;
                DeliveryDateDP.SelectedDate = DateTime.Today.AddDays(3);

                if (StatusCB.Items.Count > 0)
                    StatusCB.SelectedIndex = 0;
            }
            else
            {
                // РЕЖИМ РЕДАКТИРОВАНИЯ СУЩЕСТВУЮЩЕГО ЗАКАЗА
                Title = $"Редактирование заказа №{_currentOrder.id}";

                IdTB.Text = _currentOrder.id.ToString();
                CodeTB.Text = _currentOrder.code.ToString();
                OrderDateDP.SelectedDate = _currentOrder.orderdate;
                DeliveryDateDP.SelectedDate = _currentOrder.deliverydate;
                PvzCB.SelectedValue = _currentOrder.pvzid;
                StatusCB.SelectedValue = _currentOrder.statusid;
                UserCB.SelectedValue = _currentOrder.userid;

                // Подгружаем текущие товары этого заказа из таблицы OrderProduct
                var existingItems = Core.Context.OrderProduct
                    .Where(op => op.orderid == _currentOrder.id)
                    .ToList();

                foreach (var op in existingItems)
                {
                    var prod = Core.Context.Product.FirstOrDefault(p => p.id == op.productid);
                    if (prod != null)
                    {
                        _orderItems.Add(new OrderItemTemp
                        {
                            Product = prod,
                            Amount = op.amount // замените на op.count, если поле называется count
                        });
                    }
                }
            }
        }

        // Добавление товара в таблицу заказа
        private void AddItemBtn_Click(object sender, RoutedEventArgs e)
        {
            var selectedProduct = ProductCB.SelectedItem as Product;
            if (selectedProduct == null)
            {
                MessageBox.Show("Выберите товар из выпадающего списка.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int count;
            if (!int.TryParse(CountTB.Text, out count) || count <= 0)
            {
                MessageBox.Show("Количество товара должно быть целым положительным числом.", "Ошибка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Вычисляем реальный доступный остаток с учетом того, что часть товара уже была в этом заказе до редактирования
            int previouslyReserved = 0;
            if (_currentOrder != null)
            {
                var oldRecord = Core.Context.OrderProduct
                    .FirstOrDefault(op => op.orderid == _currentOrder.id && op.productid == selectedProduct.id);
                if (oldRecord != null)
                    previouslyReserved = oldRecord.amount; // или oldRecord.count
            }

            var existingItem = _orderItems.FirstOrDefault(i => i.Product.id == selectedProduct.id);
            int totalRequested = count + (existingItem != null ? existingItem.Amount : 0);
            int maxAvailable = selectedProduct.amount + previouslyReserved;

            if (totalRequested > maxAvailable)
            {
                MessageBox.Show($"Недостаточно товара на складе. Максимально доступно для этого заказа: {maxAvailable} {selectedProduct.per}.",
                    "Нехватка товара", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (existingItem != null)
            {
                existingItem.Amount += count;
                OrderItemsDG.Items.Refresh();
            }
            else
            {
                _orderItems.Add(new OrderItemTemp
                {
                    Product = selectedProduct,
                    Amount = count
                });
            }

            CountTB.Text = "1";
        }

        // Удаление позиции из таблицы
        private void RemoveItemBtn_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var item = btn?.DataContext as OrderItemTemp;
            if (item != null)
            {
                _orderItems.Remove(item);
            }
        }

        // Сохранение нового или обновленного заказа
        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            StringBuilder errors = new StringBuilder();

            if (OrderDateDP.SelectedDate == null)
                errors.AppendLine("• Укажите дату заказа.");
            if (DeliveryDateDP.SelectedDate == null)
                errors.AppendLine("• Укажите дату доставки.");
            if (DeliveryDateDP.SelectedDate < OrderDateDP.SelectedDate)
                errors.AppendLine("• Дата доставки не может быть раньше даты заказа.");
            if (PvzCB.SelectedValue == null)
                errors.AppendLine("• Выберите пункт выдачи.");
            if (StatusCB.SelectedValue == null)
                errors.AppendLine("• Выберите статус заказа.");
            if (UserCB.SelectedValue == null)
                errors.AppendLine("• Выберите клиента.");

            int code;
            if (!int.TryParse(CodeTB.Text, out code) || code < 100 || code > 999)
                errors.AppendLine("• Код получения должен быть трехзначным числом (например, 901).");

            if (_orderItems.Count == 0)
                errors.AppendLine("• В заказе должен быть хотя бы один товар.");

            if (errors.Length > 0)
            {
                MessageBox.Show($"Не удалось сохранить заказ. Исправьте ошибки:\n\n{errors}",
                    "Ошибка сохранения заказа", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                bool isNewOrder = (_currentOrder == null);

                if (isNewOrder)
                {
                    _currentOrder = new Order
                    {
                        id = int.Parse(IdTB.Text)
                    };
                    Core.Context.Order.Add(_currentOrder);
                }
                else
                {
                    // Если заказ редактируется: возвращаем на склад старые товары и удаляем старые записи из OrderProduct
                    var oldOrderProducts = Core.Context.OrderProduct
                        .Where(op => op.orderid == _currentOrder.id)
                        .ToList();

                    foreach (var oldOp in oldOrderProducts)
                    {
                        var prod = Core.Context.Product.FirstOrDefault(p => p.id == oldOp.productid);
                        if (prod != null)
                        {
                            prod.amount += oldOp.amount; // возвращаем старое количество на склад
                        }
                        Core.Context.OrderProduct.Remove(oldOp);
                    }
                }

                // Заполняем актуальные поля заказа
                _currentOrder.orderdate = OrderDateDP.SelectedDate.Value;
                _currentOrder.deliverydate = DeliveryDateDP.SelectedDate.Value;
                _currentOrder.pvzid = (int)PvzCB.SelectedValue;
                _currentOrder.userid = (int)UserCB.SelectedValue;
                _currentOrder.code = code;
                _currentOrder.statusid = (int)StatusCB.SelectedValue;

                // Записываем актуальный состав заказа и списываем товары со склада
                foreach (var item in _orderItems)
                {
                    var newOrderProduct = new OrderProduct
                    {
                        orderid = _currentOrder.id,
                        productid = item.Product.id,
                        amount = item.Amount // замените на count, если поле называется count
                    };
                    Core.Context.OrderProduct.Add(newOrderProduct);

                    item.Product.amount -= item.Amount;
                }

                Core.Context.SaveChanges();

                MessageBox.Show(isNewOrder
                        ? $"Заказ №{_currentOrder.id} успешно оформлен!"
                        : $"Изменения в заказе №{_currentOrder.id} успешно сохранены!",
                    "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении заказа в базу данных:\n{ex.InnerException?.Message ?? ex.Message}",
                "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}