using BiblioGo.Application.Users.Commands;
using BiblioGo.Application.Users.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
namespace BiblioGo.Wpf.Views
{
    public partial class LoginWindow : Window
    {
        private readonly UserService _userService;
        private readonly IServiceProvider _serviceProvider;

        public LoginWindow(UserService userService, IServiceProvider serviceProvider)
        {
            _userService = userService;
            _serviceProvider = serviceProvider;
            InitializeComponent();
        }
        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            LoginButton.IsEnabled = false;
            StatusText.Foreground = (System.Windows.Media.Brush)FindResource("ErrorBrush");
            try
            {
                var command = new LoginUserCommand
                {
                    Email = EmailInput.Text,
                    Password = PasswordInput.Password
                };
                var result = await _userService.LoginAsync(command);

                if (result.IsFailure)
                {
                    // Помилка валідації: показуємо її текст користувачу
                    StatusText.Text = result.Error;
                    return;
                }
                StatusText.Foreground = (System.Windows.Media.Brush)FindResource("SuccessBrush");
                StatusText.Text = $"Готово! Користувач увійшов, id: {result.Value.UserId}";
                DialogResult = true;
            }
            finally
            {
                PasswordInput.Clear();
                LoginButton.IsEnabled = true;
            }
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            var registerWindow = _serviceProvider.GetRequiredService<RegistrationWindow>();
            registerWindow.Owner = this;
            if(registerWindow.ShowDialog() == true)
            {
                StatusText.Foreground = (System.Windows.Media.Brush)FindResource("SuccessBrush");
                StatusText.Text = "Реєстрація успішна! Тепер ви можете увійти.";
            }
        }
    }
}
