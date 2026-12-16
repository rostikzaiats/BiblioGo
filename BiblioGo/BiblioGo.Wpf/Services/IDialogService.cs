namespace BiblioGo.Wpf.Services
{
    // Відкриває модальні вікна з ViewModel, щоб ViewModel не знала про конкретні вікна (і її можна було тестувати).
    // Кожен метод повертається, коли користувач закрив вікно, тож після нього таблицю можна оновити
    public interface IDialogService
    {
        void ShowBookDetails(int bookId);

        void ShowSimilarBooks(int bookId);

        void ShowAddBook();

        void ShowUpdateBook(int bookId);

        void ShowBookCopies(int bookId);

        void ShowAddBookCopies(int bookId);

        void ShowChangeCopyStatus(int inventoryNumber);

        void ShowLoanRequest(int? bookId);

        void ShowCheckCopyAvailability(int loanId);

        void ShowConfirmLoanIssue(int loanId);

        void ShowReturnBook(int loanId);

        // Питання «Так / Ні» перед незворотною дією (видалення книги, списання примірника)
        bool Confirm(string title, string message);
    }
}
