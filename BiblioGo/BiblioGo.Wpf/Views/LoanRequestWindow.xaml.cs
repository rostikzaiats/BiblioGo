using System.Windows;
using System.Windows.Media;
using BiblioGo.Application.Loans.Commands;
using BiblioGo.Application.Loans.Services;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Application.Interfaces;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Оформити заявку на отримання книги»: читач береться з поточного входу,
    // книга і філія обираються з випадайок
    public partial class LoanRequestWindow : Window
    {
        private readonly LoanService _loanService;
        private readonly LookupService _lookupService;
        private readonly ICurrentUserSession _session;

        public LoanRequestWindow(LoanService loanService, LookupService lookupService, ICurrentUserSession session)
        {
            _loanService = loanService;
            _lookupService = lookupService;
            _session = session;
            InitializeComponent();
        }

        // Книга, обрана в каталозі (іконка «Взяти книгу»): одразу підставляємо її у випадайку
        public int? BookId { get; set; }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            CreateLoanRequestButton.IsEnabled = false;

            var user = _session.User;
            if (user is null)
            {
                ReaderTextBlock.Text = "—";
                ShowError("Спочатку увійдіть у систему.");
                return;
            }

            ReaderTextBlock.Text = $"{user.FirstName} {user.LastName}";
            StatusTextBlock.Foreground = (Brush)FindResource("TextSecondaryBrush");
            StatusTextBlock.Text = "Завантаження списків...";

            var booksResult = await _lookupService.GetBooksAsync();
            if (booksResult.IsFailure)
            {
                ShowError(booksResult.Error);
                return;
            }

            var librariesResult = await _lookupService.GetLibrariesAsync();
            if (librariesResult.IsFailure)
            {
                ShowError(librariesResult.Error);
                return;
            }

            BookComboBox.ItemsSource = booksResult.Value;
            LibraryComboBox.ItemsSource = librariesResult.Value;
            StatusTextBlock.Text = string.Empty;

            if (BookId is int bookId)
            {
                BookComboBox.SelectedValue = bookId;
                LibraryComboBox.Focus();
            }
            CreateLoanRequestButton.IsEnabled = true;
        }

        private async void CreateLoanRequestButton_Click(object sender, RoutedEventArgs e)
        {
            var user = _session.User;
            if (user is null)
            {
                ShowError("Спочатку увійдіть у систему.");
                return;
            }

            if (BookComboBox.SelectedValue is not int bookId)
            {
                ShowError("Оберіть книгу.");
                return;
            }

            if (LibraryComboBox.SelectedValue is not int libraryId)
            {
                ShowError("Оберіть філію бібліотеки.");
                return;
            }

            CreateLoanRequestButton.IsEnabled = false;
            StatusTextBlock.Foreground = (Brush)FindResource("TextSecondaryBrush");
            StatusTextBlock.Text = "Оформлення заявки...";

            try
            {
                var result = await _loanService.CreateRequestAsync(new CreateLoanRequestCommand
                {
                    UserId = user.UserId,
                    BookId = bookId,
                    LibraryId = libraryId
                });

                if (result.IsFailure)
                {
                    ShowError(result.Error);
                    return;
                }

                BookComboBox.SelectedIndex = -1;
                LibraryComboBox.SelectedIndex = -1;
                StatusTextBlock.Foreground = (Brush)FindResource("SuccessBrush");
                StatusTextBlock.Text = $"Заявку оформлено, очікує підтвердження бібліотекаря. Номер заявки: {result.Value}";
            }
            finally
            {
                CreateLoanRequestButton.IsEnabled = true;
            }
        }

        private void ShowError(string message)
        {
            StatusTextBlock.Foreground = (Brush)FindResource("ErrorBrush");
            StatusTextBlock.Text = message;
        }
    }
}
