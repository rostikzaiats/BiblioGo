using BiblioGo.Application.Books.Services;
using BiblioGo.Domain.Entities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel вікна «Знайти книгу за ключовим словом в описі»: читач вводить слово (наприклад, «війна»)
    // і бачить книги, в описі яких воно є. Вікно лише прив'язується до неї
    public partial class BookSearchByDescriptionViewModel : ObservableObject
    {
        private readonly BookCatalogService _bookCatalogService;

        public BookSearchByDescriptionViewModel(BookCatalogService bookCatalogService)
        {
            _bookCatalogService = bookCatalogService;
        }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
        private string _keyword = string.Empty;

        [ObservableProperty]
        private IReadOnlyList<Book> _books = [];

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        // true — StatusMessage показується червоним як помилка
        [ObservableProperty]
        private bool _hasError;

        private bool CanSearch()
        {
            return !string.IsNullOrWhiteSpace(Keyword);
        }

        // Довжину слова перевіряє сервіс: якщо воно закоротке, сервіс поверне помилку, і ми її покажемо
        [RelayCommand(CanExecute = nameof(CanSearch))]
        private async Task SearchAsync()
        {
            HasError = false;
            StatusMessage = "Пошук...";

            var result = await _bookCatalogService.SearchByDescriptionAsync(Keyword);

            if (result.IsFailure)
            {
                Books = [];
                HasError = true;
                StatusMessage = result.Error;
                return;
            }

            Books = result.Value;
            StatusMessage = Books.Count == 0
                ? "Книг з таким словом в описі не знайдено."
                : $"Знайдено книг: {Books.Count}";
        }
    }
}
