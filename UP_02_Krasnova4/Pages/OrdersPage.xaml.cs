using System;
using System.Collections.Generic;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using UP_02_Krasnova4.Dialogs;
using UP_02_Krasnova4.Models;

namespace UP_02_Krasnova4.Pages
{
    /// <summary>
    /// Логика взаимодействия для OrdersPage.xaml
    /// </summary>
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
            OrdersLB.ItemsSource = Core.Context.Order.ToList();

            if (Core.CurrentUser.roleid != 1)
            {
                CRUDSP.Visibility = Visibility.Hidden;
            }
        }

        private void ListBoxUpdate()
        {
            OrdersLB.ItemsSource = Core.Context.Order.ToList();
        }

        private void AddBtn_Click(object sender, RoutedEventArgs e)
        {
            var dial = new OrderDialog(null);
            if (dial.ShowDialog() == true) { ListBoxUpdate(); }
        }

        private void EditBtn_Click(object sender, RoutedEventArgs e)
        {
            var selectProduct = OrdersLB.SelectedItem as Order;
            if (selectProduct == null) return;
            var dial = new OrderDialog(selectProduct);
            if (dial.ShowDialog() == true) { ListBoxUpdate(); }
        }

        private void DeleteBtn_Click(object sender, RoutedEventArgs e)
        {
            var selectedOrder = OrdersLB.SelectedItem as Order;
            if (selectedOrder == null)
            {
                MessageBox.Show("Выберите заказ из списка для удаления.",
                    "Заказ не выбран", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Вы действительно хотите безвозвратно удалить заказ №{selectedOrder.id} и все его позиции?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                // 1. Находим все записи этого заказа в таблице OrderProduct
                var orderProducts = Core.Context.OrderProduct
                    .Where(op => op.orderid == selectedOrder.id)
                    .ToList();

                // 2. Возвращаем товары на склад и удаляем записи из OrderProduct
                foreach (var op in orderProducts)
                {
                    var product = Core.Context.Product.FirstOrDefault(p => p.id == op.productid);
                    if (product != null)
                    {
                        product.amount += op.amount;
                    }
                    Core.Context.OrderProduct.Remove(op);
                }

                // 3. Удаляем сам заказ
                Core.Context.Order.Remove(selectedOrder);
                Core.Context.SaveChanges();

                ListBoxUpdate();

                MessageBox.Show("Заказ и его состав успешно удалены.",
                    "Удаление выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось удалить заказ:\n{ex.InnerException?.Message ?? ex.Message}",
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
