using System.Windows;
using System.Windows.Media;
using BiblioGo.Application.Loans.Commands;
using BiblioGo.Application.Loans.Services;
using BiblioGo.Application.Interfaces;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Оформити повернення книги»: бібліотекар береться з поточного входу,
    // номер заявки вводиться вручну (його видно в «Мої позики» читача)
    public partial class ReturnBookWindow : Window
    {
        private readonly LoanService _loanService;
        private readonly ICurrentUserSession _session;

        public ReturnBookWindow(LoanService loanService, ICurrentUserSession session)
        {
            _loanService = loanService;
            _session = session;
            InitializeComponent();
        }

        // Видача, обрана в таблиці видач: її номер підставляємо одразу
        public int? LoanId { get; set; }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var user = _session.User;
            if (user is null)
            {
                LibrarianTextBlock.Text = "—";
                ReturnBookButton.IsEnabled = false;
                ShowError("Спочатку увійдіть у систему.");
                return;
            }

            LibrarianTextBlock.Text = $"{user.FirstName} {user.LastName}";

            if (LoanId is int loanId)
            {
                LoanIdTextBox.Text = loanId.ToString();
                LoanIdTextBox.IsReadOnly = true;
                ReturnBookButton.Focus();
            }
        }

        private async void ReturnBookButton_Click(object sender, RoutedEventArgs e)
        {
            var user = _session.User;
            if (user is null)
            {
                ShowError("Спочатку увійдіть у систему.");
                return;
            }

            if (!int.TryParse(LoanIdTextBox.Text, out var loanId))
            {
                ShowError("Введіть числовий номер заявки.");
                return;
            }

            ReturnBookButton.IsEnabled = false;
            StatusTextBlock.Foreground = (Brush)FindResource("TextSecondaryBrush");
            StatusTextBlock.Text = "Оформлення повернення...";

            try
            {
                var result = await _loanService.ReturnBookAsync(new ReturnBookCommand
                {
                    LoanId = loanId,
                    LibrarianId = user.UserId
                });

                if (result.IsFailure)
                {
                    ShowError(result.Error);
                    return;
                }

                LoanIdTextBox.Clear();
                StatusTextBlock.Foreground = (Brush)FindResource("SuccessBrush");
                StatusTextBlock.Text = $"Повернення за заявкою {loanId} оформлено, примірник знову вільний.";
            }
            finally
            {
                ReturnBookButton.IsEnabled = true;
            }
        }

        private void ShowError(string message)
        {
            StatusTextBlock.Foreground = (Brush)FindResource("ErrorBrush");
            StatusTextBlock.Text = message;
        }
    }
}
