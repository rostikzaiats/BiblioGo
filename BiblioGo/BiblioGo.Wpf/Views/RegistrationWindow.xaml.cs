using System.Windows;
using BiblioGo.Application.Users.Commands;
using BiblioGo.Application.Users.Services;

namespace BiblioGo.Wpf.Views
{
    public partial class RegistrationWindow : Window
    {
        private readonly UserService _userService;

        public RegistrationWindow(UserService userService)
        {
            _userService = userService;
            InitializeComponent();
        }
        private async void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            RegisterButton.IsEnabled = false;
            StatusText.Foreground = (System.Windows.Media.Brush)FindResource("ErrorBrush");

            try
            {
                var command = new RegisterUserCommand
                {
                    Email = EmailInput.Text,
                    Password = PasswordInput.Password,
                    FirstName = FirstNameInput.Text,
                    LastName = LastNameInput.Text,
                    Phone = PhoneInput.Text
                };
                var result = await _userService.RegisterAsync(command);
                if (result.IsFailure)
                {
                    // Помилка валідації: показуємо її текст користувачу
                    StatusText.Text = result.Error;
                    return;
                }
                PasswordInput.Clear();
                StatusText.Foreground = (System.Windows.Media.Brush)FindResource("SuccessBrush");
                StatusText.Text = $"Готово! Користувача створено, id: {result.Value}";
                DialogResult = true;
            }
            finally
            {
                RegisterButton.IsEnabled = true;
            }
        }
    }
}
