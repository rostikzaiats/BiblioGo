using BiblioGo.Application.Users.Services;
using BiblioGo.Domain.Enums;
using BiblioGo.Application.Interfaces;
using BiblioGo.Wpf.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;

namespace BiblioGo.Wpf
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly UserService _userService;
        private readonly ICurrentUserSession _session;
        private readonly BookCatalogView _catalogView;
        private LoansView? _loansView;

        public MainWindow(IServiceProvider serviceProvider, UserService userService, ICurrentUserSession session)
        {
            _serviceProvider = serviceProvider;
            _userService = userService;
            _session = session;
            InitializeComponent();
            // Розгорнуте вікно без системної рамки не повинно закривати панель задач
            MaxHeight = SystemParameters.WorkArea.Height + 24;
            MaxWidth = SystemParameters.WorkArea.Width + 24;
            _catalogView = serviceProvider.GetRequiredService<BookCatalogView>();
            CatalogHost.Content = _catalogView;
            PopularHost.Content = serviceProvider.GetRequiredService<PopularBooksView>();
            ShowSection(CatalogSection, "Каталог");
            ShowCurrentUser();
            ApplyRole(_session.User?.Role ?? UserRole.Reader); // ролі нема -> дефолт користувач
            ProfileMenu.AddHandler(Button.ClickEvent, new RoutedEventHandler((_, _) => ProfilePopup.IsOpen = false));
        }

        private void ShowCurrentUser()
        {
            var user = _session.User;
            if (user is null)
            {
                return;
            }

            UserNameText.Text = $"{user.FirstName} {user.LastName}";
            AvatarText.Text = user.FirstName.Length > 0 ? user.FirstName[..1].ToUpper() : "?";
        }
        private void ApplyRole(UserRole role)
        {
            var isAdmin = role == UserRole.Administrator; 

            // Розділ «Адміністрування» бачить лише адміністратор
            // (дії персоналу над книгами і видачами показують самі таблиці за роллю)
            AdminSectionButton.Visibility = ToVisibility(isAdmin);
        }

        private static Visibility ToVisibility(bool visible)
        {
            return visible ? Visibility.Visible : Visibility.Collapsed;
        }
        private void MenuToggleButton_Click(object sender, RoutedEventArgs e)
        {
            SectionsPanel.Visibility = SectionsPanel.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            ProfilePopup.HorizontalOffset = ProfileButton.ActualWidth - ProfileMenu.Width - 8;
            ProfilePopup.IsOpen = !ProfilePopup.IsOpen;
        }

        private void Window_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (ProfilePopup.IsOpen && !ProfileButton.IsMouseOver && !ProfileMenu.IsMouseOver)
            {
                ProfilePopup.IsOpen = false;
            }
        }

        private void Window_Deactivated(object? sender, EventArgs e)
        {
            ProfilePopup.IsOpen = false;
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var result = _userService.Logout();
            if (result.IsFailure)
            {
                MessageBox.Show(result.Error, "Вихід з акаунта", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ((App)App.Current).Logout(this);
        }
        // Повертаємось у каталог: оновлюємо його, бо у видачах могли змінитися примірники
        private async void CatalogSectionButton_Click(object sender, RoutedEventArgs e)
        {
            ShowSection(CatalogSection, "Каталог");
            await _catalogView.RefreshAsync();
        }

        // Розділ «Видачі» створюємо при першому відкритті; далі таблиця оновлюється сама (подія Loaded)
        private void LoanSectionButton_Click(object sender, RoutedEventArgs e)
        {
            _loansView ??= _serviceProvider.GetRequiredService<LoansView>();
            LoansSection.Content = _loansView;
            ShowSection(LoansSection, "Видачі");
        }

        private void AdminSectionButton_Click(object sender, RoutedEventArgs e)
        {
            if (_session.User?.Role == UserRole.Administrator)
            {
                ShowSection(AdminSection, "Адміністрування");
            }
        }

        private void ShowSection(FrameworkElement section, string title)
        {
            CatalogSection.Visibility = ToVisibility(section == CatalogSection);
            LoansSection.Visibility = ToVisibility(section == LoansSection);
            AdminSection.Visibility = ToVisibility(section == AdminSection);
            SectionTitleText.Text = title;

            // Tag="Active" вмикає Trigger у стилі NavButton, який підсвічує відкритий розділ
            CatalogSectionButton.Tag = section == CatalogSection ? "Active" : null;
            LoanSectionButton.Tag = section == LoansSection ? "Active" : null;
            AdminSectionButton.Tag = section == AdminSection ? "Active" : null;
        }

        private void UpdateUserProfileButton_Click(object sender, RoutedEventArgs e)
        {
            var updateUserProfileWindow = _serviceProvider.GetRequiredService<UpdateUserProfileWindow>();
            updateUserProfileWindow.Owner = this;
            updateUserProfileWindow.Show();
        }

        private void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            var changePasswordWindow = _serviceProvider.GetRequiredService<ChangePasswordWindow>();
            changePasswordWindow.Owner = this;
            changePasswordWindow.Show();
        }

        private void ChangeUserRoleButton_Click(object sender, RoutedEventArgs e)
        {
            var changeUserRoleWindow = _serviceProvider.GetRequiredService<ChangeUserRoleWindow>();
            changeUserRoleWindow.Owner = this;
            changeUserRoleWindow.Show();
        }
        private void AddLibraryButton_Click(object sender, RoutedEventArgs e)
        {
            var addLibraryWindow = _serviceProvider.GetRequiredService<AddLibraryWindow>();
            addLibraryWindow.Owner = this;
            addLibraryWindow.Show();
        }
        private void EditLibraryButton_Click(object sender, RoutedEventArgs e)
        {
            var editLibraryWindow = _serviceProvider.GetRequiredService<EditLibraryWindow>();
            editLibraryWindow.Owner = this;
            editLibraryWindow.Show();
        }
        private void DeactivateLibraryButton_Click(object sender, RoutedEventArgs e)
        {
            var deactivateLibraryWindow = _serviceProvider.GetRequiredService<DeactivateLibraryWindow>();
            deactivateLibraryWindow.Owner = this;
            deactivateLibraryWindow.Show();
        }
        private void AssignLibrarianButton_Click(object sender, RoutedEventArgs e)
        {
            var assignLibrarianWindow = _serviceProvider.GetRequiredService<AssignLibrarianWindow>();
            assignLibrarianWindow.Owner = this;
            assignLibrarianWindow.Show();
        }
    }
}
