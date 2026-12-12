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
using static System.Collections.Specialized.BitVector32;

namespace UP_02_Krasnova4.Pages
{
    /// <summary>
    /// Логика взаимодействия для CatalogPage.xaml
    /// </summary>
    public partial class CatalogPage : Page
    {
        private bool _isResetting = false;
        public CatalogPage()
        {
            InitializeComponent();
            ListBoxUpdate();

            if (Core.CurrentUser == null || Core.CurrentUser.roleid == 3) {
                FilterSP.Visibility = Visibility.Hidden;
            }

            if (Core.CurrentUser == null || Core.CurrentUser.roleid != 1)
            {
                CRUDSP.Visibility = Visibility.Hidden;
            }
        }

        private void ListBoxUpdate()
        {
            if (ProductsLB == null || SearchTB == null || SortCB == null || DiscountFilterCB == null)
                return;

            var currentProducts = Core.Context.Product.ToList();

            if (!string.IsNullOrWhiteSpace(SearchTB.Text))
            {
                string[] searchTerms = SearchTB.Text.ToLower().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                currentProducts = currentProducts.Where(p =>
                {
                    string fullText = string.Join(" ",
                        p.id ?? "",
                        p.name ?? "",
                        p.description ?? "",
                        p.per ?? "",
                        p.Catagory != null ? p.Catagory.category : "",
                        p.Manufacturer != null ? p.Manufacturer.manufacturer1 : "",
                        p.Vendor != null ? p.Vendor.vendor1 : ""
                    ).ToLower();

                    return searchTerms.All(term => fullText.Contains(term));
                }).ToList();
            }

            switch (DiscountFilterCB.SelectedIndex)
            {
                case 1: // 0-11,99%
                    currentProducts = currentProducts.Where(p => p.dicsount >= 0 && p.dicsount < 12).ToList();
                    break;
                case 2: // 12-18,99%
                    currentProducts = currentProducts.Where(p => p.dicsount >= 12 && p.dicsount < 19).ToList();
                    break;
                case 3: // 19% и более
                    currentProducts = currentProducts.Where(p => p.dicsount >= 19).ToList();
                    break;
            }

            switch (SortCB.SelectedIndex)
            {
                case 1: currentProducts = currentProducts.OrderBy(p => p.price).ToList(); break;
                case 2: currentProducts = currentProducts.OrderByDescending(p => p.price).ToList(); break;
                case 3: currentProducts = currentProducts.OrderBy(p => p.amount).ToList(); break;
                case 4: currentProducts = currentProducts.OrderByDescending(p => p.amount).ToList(); break;
                case 5: currentProducts = currentProducts.OrderBy(p => p.dicsount).ToList(); break;
                case 6: currentProducts = currentProducts.OrderByDescending(p => p.dicsount).ToList(); break;
            }

            ProductsLB.ItemsSource = currentProducts;
        }

        private void SearchTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            ListBoxUpdate();
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            ListBoxUpdate();
        }

        private void ResetFilterBtn_Click(object sender, RoutedEventArgs e)
        {
            _isResetting = true; // Блокируем лишние перерисовки списка во время сброса

            SearchTB.Text = string.Empty;
            SortCB.SelectedIndex = 0;           // "Без сортировки"
            DiscountFilterCB.SelectedIndex = 0; // "Все диапазоны"

            _isResetting = false;
            ListBoxUpdate(); // Один раз обновляем весь список
        }

        private void AddBtn_Click(object sender, RoutedEventArgs e)
        {
            var dial = new ProductDialog(null);
            if (dial.ShowDialog() == true) { ListBoxUpdate(); }
        }

        private void EditBtn_Click(object sender, RoutedEventArgs e)
        {
            var selectProduct = ProductsLB.SelectedItem as Product;
            if (selectProduct == null) return;
            var dial = new ProductDialog(selectProduct);
            if (dial.ShowDialog() == true) { ListBoxUpdate(); }
        }

        private void DeleteBtn_Click(object sender, RoutedEventArgs e)
        {
            var selectedProduct = ProductsLB.SelectedItem as Product;
            if (selectedProduct == null)
            {
                MessageBox.Show("Пожалуйста, выберите товар из списка, который хотите удалить.",
                    "Товар не выбран", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isInOrders = Core.Context.OrderProduct.Any(op => op.productid == selectedProduct.id);
            if (isInOrders)
            {
                MessageBox.Show($"Товар «{selectedProduct.name}» (артикул {selectedProduct.id}) нельзя удалить, так как он присутствует в оформленных заказах.",
                    "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBoxResult confirm = MessageBox.Show(
                $"Вы действительно хотите безвозвратно удалить товар «{selectedProduct.name}» (артикул {selectedProduct.id})?\n\nЭто действие нельзя отменить.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                string imageToDelete = selectedProduct.picture;

                Core.Context.Product.Remove(selectedProduct);
                Core.Context.SaveChanges();

                // Удаляем файл изображения из папки приложения, если это не заглушка
                if (!string.IsNullOrWhiteSpace(imageToDelete) && imageToDelete != "picture.png")
                {
                    string imagePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", imageToDelete);
                    if (System.IO.File.Exists(imagePath))
                    {
                        try { System.IO.File.Delete(imagePath); } catch { /* Игнорируем, если файл еще занят превью */ }
                    }
                }

                ListBoxUpdate(); // Обновляем список товаров на экране

                MessageBox.Show("Товар успешно удален из базы данных.",
                    "Удаление выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось удалить товар из-за ошибки базы данных:\n{ex.InnerException?.Message ?? ex.Message}",
                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
