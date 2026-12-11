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
using UP_02_Krasnova4.Models;

namespace UP_02_Krasnova4.Pages
{
    /// <summary>
    /// Логика взаимодействия для SignInPage.xaml
    /// </summary>
    public partial class SignInPage : Page
    {
        public SignInPage()
        {
            InitializeComponent();
        }

        private void EnterBtn_Click(object sender, RoutedEventArgs e)
        {
            List<User> users = Core.Context.User.ToList();
            if (users.FirstOrDefault(x => x.login == LoginTB.Text) is User user)
            {
                if (user.password == PasswordTB.Text)
                {
                    Core.CurrentUser = user;
                    NavigationService.Navigate(new MainPage());
                }
                else
                {
                    MessageBox.Show("Пароль неверный!");
                }
            }
            else
            {
                MessageBox.Show("Пользватель не найден!");
            }
        }

        private void GuestBtn_Click(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            NavigationService.Navigate(new MainPage());
        }
    }
}
