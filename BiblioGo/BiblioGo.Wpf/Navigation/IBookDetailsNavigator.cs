namespace BiblioGo.Wpf.Navigation
{
    // Відкрити вікно «Інформація про книгу» одразу з потрібною книгою (наприклад, подвійним кліком у списку).
    // Інтерфейс, щоб ViewModel не залежали від вікон і їх можна було тестувати без UI
    public interface IBookDetailsNavigator
    {
        void ShowBookDetails(int bookId);
    }
}
