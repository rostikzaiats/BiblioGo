using BiblioGo.Application.Books.Services;
using BiblioGo.Domain.Entities;
using BiblioGo.Wpf.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel вікна «Знайти книгу за ключовим словом в описі»: читач вводить слово (наприклад, «війна»)
    // і бачить книги, в описі яких воно є. Вікно лише прив'язується до неї
    public partial class BookSearchByDescriptionViewModel : ObservableObject
    {
        private const string SearchHint = "Введіть слово з опису книги, наприклад «кохання», і натисніть «Знайти»";

        private readonly BookCatalogService _bookCatalogService;
        private readonly IBookDetailsNavigator _bookDetailsNavigator;

        public BookSearchByDescriptionViewModel(BookCatalogService bookCatalogService, IBookDetailsNavigator bookDetailsNavigator)
        {
            _bookCatalogService = bookCatalogService;
            _bookDetailsNavigator = bookDetailsNavigator;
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

        // Текст у порожній таблиці: підказка, що робити, або «не знайдено» після пошуку
        [ObservableProperty]
        private string _emptyListText = SearchHint;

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
                EmptyListText = SearchHint;
                HasError = true;
                StatusMessage = result.Error;
                return;
            }

            Books = result.Value;
            EmptyListText = "Книг з таким словом в описі не знайдено. Спробуйте інше слово";
            StatusMessage = Books.Count == 0 ? string.Empty : $"Знайдено книг: {Books.Count}";
        }

        // Подвійний клік або Enter на книзі в таблиці
        [RelayCommand]
        private void OpenBookDetails(Book? book)
        {
            if (book is not null)
            {
                _bookDetailsNavigator.ShowBookDetails(book.Id);
            }
        }
    }
}
