using System.Windows;
using BiblioGo.Wpf.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BiblioGo.Wpf.Services
{
    // Створює вікна через DI-контейнер, передає їм обраний запис (книгу, примірник, заявку) і показує модально
    public class DialogService : IDialogService
    {
        private readonly IServiceProvider _serviceProvider;

        public DialogService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public void ShowBookDetails(int bookId) => Show<BookDetailsWindow>(window => window.BookId = bookId);

        public void ShowSimilarBooks(int bookId) => Show<SimilarBooksWindow>(window => window.BookId = bookId);

        public void ShowAddBook() => Show<AddBookWindow>(_ => { });

        public void ShowUpdateBook(int bookId) => Show<UpdateBookWindow>(window => window.BookId = bookId);

        public void ShowBookCopies(int bookId) => Show<BookCopiesWindow>(window => window.BookId = bookId);

        public void ShowAddBookCopies(int bookId) => Show<AddBookCopiesWindow>(window => window.BookId = bookId);

        public void ShowChangeCopyStatus(int inventoryNumber) =>
            Show<ChangeBookCopyStatusWindow>(window => window.InventoryNumber = inventoryNumber);

        public void ShowLoanRequest(int? bookId) => Show<LoanRequestWindow>(window => window.BookId = bookId);

        public void ShowCheckCopyAvailability(int loanId) => Show<CheckCopyAvailabilityWindow>(window => window.LoanId = loanId);

        public void ShowConfirmLoanIssue(int loanId) => Show<ConfirmLoanIssueWindow>(window => window.LoanId = loanId);

        public void ShowReturnBook(int loanId) => Show<ReturnBookWindow>(window => window.LoanId = loanId);

        public bool Confirm(string title, string message)
        {
            return MessageBox.Show(GetOwner(), message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
                == MessageBoxResult.Yes;
        }

        private void Show<TWindow>(Action<TWindow> setup)
            where TWindow : Window
        {
            var window = _serviceProvider.GetRequiredService<TWindow>();
            setup(window);
            window.Owner = GetOwner();
            window.ShowDialog();
        }

        // Власник — активне вікно (з вікна примірників відкриваємо діалоги поверх нього), інакше головне
        private static Window GetOwner()
        {
            var windows = System.Windows.Application.Current.Windows.OfType<Window>();
            return windows.FirstOrDefault(window => window.IsActive) ?? System.Windows.Application.Current.MainWindow;
        }
    }
}
