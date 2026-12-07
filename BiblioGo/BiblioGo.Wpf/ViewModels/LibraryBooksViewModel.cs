using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Lookups.Dtos;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Wpf.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel вікна «Книги, доступні в бібліотеці»: читач обирає філію і одразу бачить,
    // які книги там можна взяти зараз і скільки вільних примірників. Вікно лише прив'язується до неї
    public partial class LibraryBooksViewModel : ObservableObject
    {
        private const string SelectLibraryHint = "Оберіть бібліотеку, і тут з'являться книги, які там можна взяти зараз";

        private readonly BookCatalogService _bookCatalogService;
        private readonly LookupService _lookupService;
        private readonly IBookDetailsNavigator _bookDetailsNavigator;

        public LibraryBooksViewModel(
            BookCatalogService bookCatalogService,
            LookupService lookupService,
            IBookDetailsNavigator bookDetailsNavigator)
        {
            _bookCatalogService = bookCatalogService;
            _lookupService = lookupService;
            _bookDetailsNavigator = bookDetailsNavigator;
        }

        [ObservableProperty]
        private IReadOnlyList<LookupItemDto> _libraries = [];

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ShowBooksCommand))]
        private LookupItemDto? _selectedLibrary;

        [ObservableProperty]
        private IReadOnlyList<LibraryBookDto> _books = [];

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        // true — StatusMessage показується червоним як помилка
        [ObservableProperty]
        private bool _hasError;

        // Текст у порожній таблиці: підказка, що робити, або «немає вільних книг» після пошуку
        [ObservableProperty]
        private string _emptyListText = SelectLibraryHint;

        // Обрали бібліотеку — одразу показуємо її книги (книги попередньої ховаються в ShowBooksAsync)
        partial void OnSelectedLibraryChanged(LookupItemDto? value)
        {
            if (value is not null)
            {
                ShowBooksCommand.Execute(null);
            }
        }

        [RelayCommand]
        private async Task LoadAsync()
        {
            ShowInfo("Завантаження списку бібліотек...");

            var result = await _lookupService.GetLibrariesAsync();
            if (result.IsFailure)
            {
                ShowError(result.Error);
                return;
            }

            Libraries = result.Value;
            ShowInfo(Libraries.Count == 0 ? "У мережі ще немає бібліотек." : string.Empty);
        }

        private bool CanShowBooks()
        {
            return SelectedLibrary is not null;
        }

        // Показати (або оновити) книги обраної бібліотеки.
        // AllowConcurrentExecutions: якщо бібліотеку змінили під час завантаження, новий пошук стартує одразу,
        // а відповідь для попередньої бібліотеки відкидаємо, щоб не показати не ті книги
        [RelayCommand(CanExecute = nameof(CanShowBooks), AllowConcurrentExecutions = true)]
        private async Task ShowBooksAsync()
        {
            var library = SelectedLibrary;
            Books = [];
            EmptyListText = string.Empty;
            ShowInfo("Пошук книг...");

            var query = new GetLibraryBooksQuery { LibraryId = library?.Id ?? 0 };
            var result = await _bookCatalogService.GetAvailableBooksInLibraryAsync(query);

            if (!ReferenceEquals(library, SelectedLibrary))
            {
                return;
            }

            if (result.IsFailure)
            {
                EmptyListText = SelectLibraryHint;
                ShowError(result.Error);
                return;
            }

            Books = result.Value;
            EmptyListText = "Зараз у цій бібліотеці немає вільних книг";
            ShowInfo(Books.Count == 0
                ? string.Empty
                : $"Книг, які можна взяти: {Books.Count}, вільних примірників: {Books.Sum(book => book.AvailableCopies)}");
        }

        // Подвійний клік або Enter на книзі в таблиці
        [RelayCommand]
        private void OpenBookDetails(LibraryBookDto? book)
        {
            if (book is not null)
            {
                _bookDetailsNavigator.ShowBookDetails(book.BookId);
            }
        }

        private void ShowInfo(string message)
        {
            HasError = false;
            StatusMessage = message;
        }

        private void ShowError(string message)
        {
            HasError = true;
            StatusMessage = message;
        }
    }
}
