using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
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
    /// <summary>
    /// Логика взаимодействия для ProductDialog.xaml
    /// </summary>
    public partial class ProductDialog : Window
    {
        private Product _currentProduct;
        private string _selectedNewImagePath;
        private string _oldImageName;

        public ProductDialog(Product selectedProduct)
        {
            InitializeComponent();
            _currentProduct = selectedProduct;

            // Загружаем справочники из БД (замените имена таблиц, если в EF они написаны с большой буквы)
            CategoryCB.ItemsSource = Core.Context.Catagory.ToList();
            ManufacturerCB.ItemsSource = Core.Context.Manufacturer.ToList();
            VendorCB.ItemsSource = Core.Context.Vendor.ToList();

            if (_currentProduct == null)
            {
                // Режим добавления нового товара: скрываем ID
                Title = "Добавление товара";
                IdLabel.Visibility = Visibility.Collapsed;
                IdTB.Visibility = Visibility.Collapsed;
            }
            else
            {
                // Режим редактирования: подгружаем данные из БД
                Title = "Редактирование товара";
                IdTB.Text = _currentProduct.id;
                NameTB.Text = _currentProduct.name;
                CategoryCB.SelectedValue = _currentProduct.categoryid; // Обратите внимание на букву 'q' как в БД
                ManufacturerCB.SelectedValue = _currentProduct.manufacturerid;
                VendorCB.SelectedValue = _currentProduct.vendorid;
                PriceTB.Text = _currentProduct.price.ToString("0.##");
                PerTB.Text = _currentProduct.per;
                AmountTB.Text = _currentProduct.amount.ToString();
                DiscountTB.Text = _currentProduct.dicsount.ToString(); // Опечатка 'dicsount' как в БД
                DescriptionTB.Text = _currentProduct.description;

                _oldImageName = _currentProduct.picture;
                LoadPreviewImage(_oldImageName);
            }
        }

        // Загрузка картинки в превью (из папки Images или заглушки picture.png)
        private void LoadPreviewImage(string imageName)
        {
            if (!string.IsNullOrWhiteSpace(imageName))
            {
                string localPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", imageName);
                if (File.Exists(localPath))
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(localPath);
                    bmp.CacheOption = BitmapCacheOption.OnLoad; // Чтобы не блокировать файл при удалении
                    bmp.EndInit();
                    ProductImage.Source = bmp;
                    return;
                }
            }
            ProductImage.Source = new BitmapImage(new Uri("pack://application:,,,/Images/picture.png"));
        }

        private void SelectImageBtn_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "Выберите изображение товара",
                Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };

            if (dlg.ShowDialog() == true)
            {
                _selectedNewImagePath = dlg.FileName;
                ProductImage.Source = new BitmapImage(new Uri(_selectedNewImagePath));
            }
        }

        // Генерация уникального 6-значного артикула (формат C346F5 как в вашей БД)
        private string GenerateUniqueArticle()
        {
            const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string digits = "0123456789";
            Random rnd = new Random();
            string article;

            do
            {
                article = $"{letters[rnd.Next(letters.Length)]}" +
                          $"{digits[rnd.Next(digits.Length)]}" +
                          $"{digits[rnd.Next(digits.Length)]}" +
                          $"{digits[rnd.Next(digits.Length)]}" +
                          $"{letters[rnd.Next(letters.Length)]}" +
                          $"{digits[rnd.Next(digits.Length)]}";
            }
            while (Core.Context.Product.Any(p => p.id == article));

            return article;
        }

        // Сохранение фото с ограничением размера 300x200 px и удалением старого файла
        private string SaveResizedImage(string sourceFilePath)
        {
            string imagesDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            if (!Directory.Exists(imagesDir))
                Directory.CreateDirectory(imagesDir);

            string newFileName = Guid.NewGuid().ToString("N").Substring(0, 8) + ".jpg";
            string destPath = System.IO.Path.Combine(imagesDir, newFileName);

            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(sourceFilePath);
            bitmap.DecodePixelWidth = 300;
            bitmap.DecodePixelHeight = 200;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();

            JpegBitmapEncoder encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = new FileStream(destPath, FileMode.Create))
            {
                encoder.Save(stream);
            }

            // Удаляем старое фото из папки, если оно было
            if (!string.IsNullOrEmpty(_oldImageName) && _oldImageName != "picture.png")
            {
                string oldPath = System.IO.Path.Combine(imagesDir, _oldImageName);
                if (File.Exists(oldPath))
                {
                    try { File.Delete(oldPath); } catch { }
                }
            }

            return newFileName;
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            // 1. Проверка корректности заполнения полей
            StringBuilder errors = new StringBuilder();

            if (string.IsNullOrWhiteSpace(NameTB.Text))
                errors.AppendLine("• Введите наименование товара.");
            if (CategoryCB.SelectedValue == null)
                errors.AppendLine("• Выберите категорию из списка.");
            if (ManufacturerCB.SelectedValue == null)
                errors.AppendLine("• Выберите производителя из списка.");
            if (VendorCB.SelectedValue == null)
                errors.AppendLine("• Выберите поставщика из списка.");
            if (!decimal.TryParse(PriceTB.Text.Replace('.', ','), out decimal price) || price < 0)
                errors.AppendLine("• Цена должна быть неотрицательным числом (копейки вводятся через запятую).");
            if (string.IsNullOrWhiteSpace(PerTB.Text))
                errors.AppendLine("• Укажите единицу измерения (например, шт.).");
            if (!int.TryParse(AmountTB.Text, out int amount) || amount < 0)
                errors.AppendLine("• Количество на складе не может быть отрицательным целым числом.");
            if (!int.TryParse(DiscountTB.Text, out int discount) || discount < 0 || discount > 100)
                errors.AppendLine("• Действующая скидка должна быть целым числом от 0 до 100.");

            if (errors.Length > 0)
            {
                MessageBox.Show($"Не удалось сохранить товар. Исправьте следующие ошибки:\n\n{errors}",
                    "Ошибка ввода данных", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 2. Сохранение в базу данных
            try
            {
                if (_currentProduct == null)
                {
                    _currentProduct = new Product
                    {
                        id = GenerateUniqueArticle()
                    };
                    Core.Context.Product.Add(_currentProduct);
                }

                _currentProduct.name = NameTB.Text.Trim();
                _currentProduct.categoryid = (int)CategoryCB.SelectedValue;
                _currentProduct.manufacturerid = (int)ManufacturerCB.SelectedValue;
                _currentProduct.vendorid = (int)VendorCB.SelectedValue;
                _currentProduct.price = price;
                _currentProduct.per = PerTB.Text.Trim();
                _currentProduct.amount = amount;
                _currentProduct.dicsount = discount;
                _currentProduct.description = DescriptionTB.Text.Trim();

                if (!string.IsNullOrEmpty(_selectedNewImagePath))
                {
                    _currentProduct.picture = SaveResizedImage(_selectedNewImagePath);
                }

                Core.Context.SaveChanges();

                MessageBox.Show("Данные товара успешно сохранены!", "Сохранение выполнено",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Произошла ошибка при записи в базу данных:\n{ex.InnerException?.Message ?? ex.Message}",
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
