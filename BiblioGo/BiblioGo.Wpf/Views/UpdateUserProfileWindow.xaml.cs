using BiblioGo.Application.Users.Commands;
using BiblioGo.Application.Users.Services;
using BiblioGo.Application.Interfaces;
using System.Windows;

namespace BiblioGo.Wpf.Views
{
    /// <summary>
    /// Interaction logic for UpdateUserProfileWindow.xaml
    /// </summary>
    public partial class UpdateUserProfileWindow : Window
    {
        private readonly UserService _userService;
        private readonly ICurrentUserSession _session;

        public UpdateUserProfileWindow(UserService userService, ICurrentUserSession session)
        {
            _userService = userService;
            _session = session;
            InitializeComponent();
            if (_session.User != null)
            {
                FirstNameInput.Text = _session.User.FirstName;
                LastNameInput.Text = _session.User.LastName;
                PhoneInput.Text = _session.User.Phone;
            }
        }
        private async void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            var user = _session.User;
            if (user is null) { StatusText.Text = "Спочатку увійдіть."; return; }
            UpdateButton.IsEnabled = false;
            StatusText.Foreground = (System.Windows.Media.Brush)FindResource("ErrorBrush");
            try
            {
                var command = new UpdateUserCommand {
                    UserId = user.UserId,
                    FirstName = FirstNameInput.Text,
                    LastName = LastNameInput.Text,
                    Phone = PhoneInput.Text
                };
                var result = await _userService.UpdateUserAsync(command);
                if (result.IsFailure)
                {
                    // Помилка валідації: показуємо її текст користувачу
                    StatusText.Text = result.Error;
                    return ;
                }
                // Сервіс зберіг обрізані значення, тож у сесію кладемо такі самі
                user.FirstName = command.FirstName.Trim();
                user.LastName = command.LastName.Trim();
                user.Phone = command.Phone.Trim();
                StatusText.Foreground = (System.Windows.Media.Brush)FindResource("SuccessBrush");
                StatusText.Text = "Готово! Профіль оновлено";
            }
            finally
            {
                UpdateButton.IsEnabled = true;
            }
        }
    }
}
