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

namespace UP_02_Krasnova4.Pages
{
    /// <summary>
    /// Логика взаимодействия для MainPage.xaml
    /// </summary>
    public partial class MainPage : Page
    {
        public MainPage()
        {
            InitializeComponent();

            if (Core.CurrentUser == null) { FIOTB.Text += "Гость"; }
            else { FIOTB.Text += Core.CurrentUser.Fio.fio1; }

            if (Core.CurrentUser == null || Core.CurrentUser.roleid == 3) { OrdersBtn.IsEnabled = false; }
        }

        private void ProductsBtn_Click(object sender, RoutedEventArgs e)
        {
            SecondFrame.NavigationService.Navigate(new CatalogPage());
        }

        private void OrdersBtn_Click(object sender, RoutedEventArgs e)
        {
            SecondFrame.NavigationService.Navigate(new OrdersPage());
        }

        private void ExitBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new SignInPage());
        }
    }
}
