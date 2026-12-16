using BiblioGo.Application.Books.Commands;
using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Lookups.Dtos;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Domain.Enums;
using BiblioGo.Wpf.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel вкладки «Усі книги»: одна таблиця каталогу замість окремих вікон пошуку, фільтрів і фонду.
    // Пошук за назвою/автором/описом, фільтри-випадайки (жанр, філія), рік, сортування по кліку на колонку,
    // сторінки. Дії над книгою — іконки в рядку; редагування і видалення бачать лише бібліотекар і адміністратор
    public partial class CatalogViewModel : ObservableObject
    {
        public const int PageSize = 10;
        public const string AllGenres = "Усі жанри";
        public const string AllLibraries = "Усі бібліотеки";

        private readonly BookCatalogService _bookCatalogService;
        private readonly BookCopyService _bookCopyService;
        private readonly LookupService _lookupService;
        private readonly IDialogService _dialogs;

        // Фільтри, з якими показано поточну сторінку: гортання сторінок і сортування працюють саме з ними
        private GetCatalogQuery _appliedQuery = new() { PageSize = PageSize };
        private bool _isLoaded;

        // Поки програмно заповнюємо випадайки, їхня зміна не повинна запускати пошук
        private bool _isUpdatingFilters;

        public CatalogViewModel(
            BookCatalogService bookCatalogService,
            BookCopyService bookCopyService,
            LookupService lookupService,
            ICurrentUserSession session,
            IDialogService dialogs)
        {
            _bookCatalogService = bookCatalogService;
            _bookCopyService = bookCopyService;
            _lookupService = lookupService;
            _dialogs = dialogs;

            var role = session.User?.Role ?? UserRole.Reader;
            IsStaff = role is UserRole.Librarian or UserRole.Administrator;
            _selectedSearchField = SearchFields[0];
        }

        // Бібліотекар і адміністратор керують фондом; читач може лише переглядати книги і подавати заявки
        public bool IsStaff { get; }

        public bool IsReader => !IsStaff;

        public IReadOnlyList<SearchFieldOption> SearchFields { get; } =
        [
            new("За назвою", CatalogSearchField.Title),
            new("За автором", CatalogSearchField.Author),
            new("За описом", CatalogSearchField.Description)
        ];

        [ObservableProperty]
        private SearchFieldOption _selectedSearchField;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private IReadOnlyList<string> _genres = [AllGenres];

        [ObservableProperty]
        private string? _selectedGenre = AllGenres;

        [ObservableProperty]
        private string _yearText = string.Empty;

        [ObservableProperty]
        private IReadOnlyList<LookupItemDto> _libraries = [new() { Id = 0, Name = AllLibraries }];

        [ObservableProperty]
        private LookupItemDto? _selectedLibrary;

        [ObservableProperty]
        private IReadOnlyList<CatalogBookDto> _books = [];

        [ObservableProperty]
        private string _pageText = string.Empty;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        // true — StatusMessage показується червоним як помилка
        [ObservableProperty]
        private bool _hasError;

        // true — StatusMessage зелений (наприклад, книгу видалено)
        [ObservableProperty]
        private bool _isSuccess;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
        private int _pageNumber = 1;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
        private int _totalPages;

        // Колонка, за якою зараз відсортовано (Title, Author, Genre, Year), і напрямок — для стрілки в заголовку
        public string SortColumn { get; private set; } = nameof(CatalogBookDto.Title);

        public bool SortDescending { get; private set; }

        // Зміна випадайки одразу оновлює таблицю, як на сайтах; текст пошуку і рік — після Enter або «Знайти»
        partial void OnSelectedGenreChanged(string? value) => ApplyFilterChange();

        partial void OnSelectedLibraryChanged(LookupItemDto? value) => ApplyFilterChange();

        partial void OnSelectedSearchFieldChanged(SearchFieldOption value)
        {
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                ApplyFilterChange();
            }
        }

        private async void ApplyFilterChange()
        {
            if (_isLoaded && !_isUpdatingFilters)
            {
                await SearchAsync();
            }
        }

        // Перше відкриття вкладки: випадайки і перша сторінка. Повторне — лише оновлення
        [RelayCommand]
        private async Task LoadAsync()
        {
            if (_isLoaded)
            {
                await RefreshAsync();
                return;
            }

            ShowInfo("Завантаження каталогу...");
            await LoadFiltersAsync();
            _isLoaded = true;
            await LoadPageAsync(CreateQuery(pageNumber: 1));
        }

        // Оновити таблицю з тими самими фільтрами (після додавання, редагування чи видалення книги)
        public async Task RefreshAsync()
        {
            if (!_isLoaded)
            {
                return;
            }

            await LoadFiltersAsync();
            await LoadPageAsync(_appliedQuery);

            // Книг стало менше і поточної сторінки вже немає — показуємо останню
            if (TotalPages > 0 && _appliedQuery.PageNumber > TotalPages)
            {
                await LoadPageAsync(WithPage(_appliedQuery, TotalPages));
            }
        }

        [RelayCommand]
        private async Task SearchAsync()
        {
            await LoadPageAsync(CreateQuery(pageNumber: 1));
        }

        // Скинути пошук і всі фільтри
        [RelayCommand]
        private async Task ClearFiltersAsync()
        {
            _isUpdatingFilters = true;
            SearchText = string.Empty;
            YearText = string.Empty;
            SelectedGenre = AllGenres;
            SelectedLibrary = Libraries.FirstOrDefault();
            _isUpdatingFilters = false;

            await SearchAsync();
        }

        private bool CanGoPrevious() => PageNumber > 1;

        private bool CanGoNext() => PageNumber < TotalPages;

        [RelayCommand(CanExecute = nameof(CanGoPrevious))]
        private async Task PreviousPageAsync()
        {
            await LoadPageAsync(WithPage(_appliedQuery, _appliedQuery.PageNumber - 1));
        }

        [RelayCommand(CanExecute = nameof(CanGoNext))]
        private async Task NextPageAsync()
        {
            await LoadPageAsync(WithPage(_appliedQuery, _appliedQuery.PageNumber + 1));
        }

        // Клік по заголовку колонки: та сама колонка — змінюємо напрямок, інша — сортуємо за зростанням.
        // Сортує сервіс (усі сторінки), а не таблиця (лише поточну сторінку)
        [RelayCommand]
        private async Task SortAsync(string? column)
        {
            if (column is null || ToSortBy(column, descending: false) is null)
            {
                return;
            }

            SortDescending = column == SortColumn && !SortDescending;
            SortColumn = column;

            var query = WithPage(_appliedQuery, 1);
            query.SortBy = ToSortBy(column, SortDescending)!.Value;
            await LoadPageAsync(query);
        }

        public static CatalogSortBy? ToSortBy(string column, bool descending)
        {
            return column switch
            {
                nameof(CatalogBookDto.Title) => descending ? CatalogSortBy.TitleDescending : CatalogSortBy.Title,
                nameof(CatalogBookDto.Author) => descending ? CatalogSortBy.AuthorDescending : CatalogSortBy.Author,
                nameof(CatalogBookDto.Genre) => descending ? CatalogSortBy.GenreDescending : CatalogSortBy.Genre,
                nameof(CatalogBookDto.Year) => descending ? CatalogSortBy.YearNewest : CatalogSortBy.YearOldest,
                _ => null
            };
        }

        // ---------- Дії над книгою (іконки в рядку) ----------

        [RelayCommand]
        private void ShowDetails(CatalogBookDto? book)
        {
            if (book is not null)
            {
                _dialogs.ShowBookDetails(book.Id);
            }
        }

        [RelayCommand]
        private void ShowSimilar(CatalogBookDto? book)
        {
            if (book is not null)
            {
                _dialogs.ShowSimilarBooks(book.Id);
            }
        }

        [RelayCommand]
        private void RequestLoan(CatalogBookDto? book)
        {
            if (book is not null)
            {
                _dialogs.ShowLoanRequest(book.Id);
            }
        }

        // Подвійний клік по рядку: працівник відкриває примірники книги, читач — інформацію про неї
        [RelayCommand]
        private async Task OpenBookAsync(CatalogBookDto? book)
        {
            if (book is null)
            {
                return;
            }

            if (IsStaff)
            {
                await OpenCopiesAsync(book);
            }
            else
            {
                _dialogs.ShowBookDetails(book.Id);
            }
        }

        // Примірники книги: там додають, списують і змінюють статус примірників, тож потім оновлюємо колонку «Бібліотеки»
        [RelayCommand]
        private async Task OpenCopiesAsync(CatalogBookDto? book)
        {
            if (book is null || !IsStaff)
            {
                return;
            }

            _dialogs.ShowBookCopies(book.Id);
            await RefreshAsync();
        }

        [RelayCommand]
        private async Task AddBookAsync()
        {
            if (!IsStaff)
            {
                return;
            }

            _dialogs.ShowAddBook();
            await RefreshAsync();
        }

        [RelayCommand]
        private async Task EditBookAsync(CatalogBookDto? book)
        {
            if (book is null || !IsStaff)
            {
                return;
            }

            _dialogs.ShowUpdateBook(book.Id);
            await RefreshAsync();
        }

        [RelayCommand]
        private async Task DeleteBookAsync(CatalogBookDto? book)
        {
            if (book is null || !IsStaff)
            {
                return;
            }

            var confirmed = _dialogs.Confirm(
                "Видалити книгу",
                $"Видалити книгу «{book.Title}» ({book.Author}) з каталогу разом з усіма її примірниками?\n\nЦю дію не можна скасувати.");
            if (!confirmed)
            {
                return;
            }

            var result = await _bookCopyService.DeleteBookAsync(new DeleteBookCommand { BookId = book.Id });
            if (result.IsFailure)
            {
                ShowError(result.Error);
                return;
            }

            await RefreshAsync();
            ShowSuccess($"Книгу «{book.Title}» видалено з каталогу.");
        }

        // ---------- Завантаження ----------

        // Жанри і філії для випадайок; обраний пункт лишається обраним, якщо він досі є у списку
        private async Task LoadFiltersAsync()
        {
            var genresResult = await _bookCatalogService.GetGenresAsync();
            var librariesResult = await _lookupService.GetLibrariesAsync();

            _isUpdatingFilters = true;
            try
            {
                if (genresResult.IsSuccess)
                {
                    var selectedGenre = SelectedGenre;
                    Genres = new[] { AllGenres }.Concat(genresResult.Value).ToList();
                    SelectedGenre = selectedGenre is not null && Genres.Contains(selectedGenre) ? selectedGenre : AllGenres;
                }

                if (librariesResult.IsSuccess)
                {
                    var selectedLibraryId = SelectedLibrary?.Id ?? 0;
                    Libraries = new[] { new LookupItemDto { Id = 0, Name = AllLibraries } }.Concat(librariesResult.Value).ToList();
                    SelectedLibrary = Libraries.FirstOrDefault(library => library.Id == selectedLibraryId) ?? Libraries[0];
                }
            }
            finally
            {
                _isUpdatingFilters = false;
            }

            if (genresResult.IsFailure)
            {
                ShowError(genresResult.Error);
            }
            else if (librariesResult.IsFailure)
            {
                ShowError(librariesResult.Error);
            }
        }

        private GetCatalogQuery CreateQuery(int pageNumber)
        {
            return new GetCatalogQuery
            {
                SearchText = SearchText,
                SearchField = SelectedSearchField.Value,
                Genre = SelectedGenre == AllGenres ? null : SelectedGenre,
                Year = YearText,
                LibraryId = SelectedLibrary is { Id: > 0 } library ? library.Id : null,
                SortBy = ToSortBy(SortColumn, SortDescending) ?? CatalogSortBy.Title,
                PageNumber = pageNumber,
                PageSize = PageSize
            };
        }

        private static GetCatalogQuery WithPage(GetCatalogQuery query, int pageNumber)
        {
            return new GetCatalogQuery
            {
                SearchText = query.SearchText,
                SearchField = query.SearchField,
                Genre = query.Genre,
                Year = query.Year,
                LibraryId = query.LibraryId,
                SortBy = query.SortBy,
                PageNumber = pageNumber,
                PageSize = query.PageSize
            };
        }

        private async Task LoadPageAsync(GetCatalogQuery query)
        {
            ShowInfo("Завантаження...");

            var result = await _bookCatalogService.GetCatalogAsync(query);
            if (result.IsFailure)
            {
                // Помилка валідації (наприклад, неправильний рік): попередня сторінка лишається на екрані
                ShowError(result.Error);
                return;
            }

            var page = result.Value;
            _appliedQuery = query;
            Books = page.Books;
            TotalPages = page.TotalPages;
            PageNumber = page.PageNumber;
            PageText = page.TotalCount == 0
                ? string.Empty
                : $"Сторінка {page.PageNumber} з {page.TotalPages} · знайдено книг: {page.TotalCount}";
            ShowInfo(page.TotalCount == 0 ? "Книг за цими умовами не знайдено." : string.Empty);
        }

        private void ShowInfo(string message)
        {
            HasError = false;
            IsSuccess = false;
            StatusMessage = message;
        }

        private void ShowError(string message)
        {
            IsSuccess = false;
            HasError = true;
            StatusMessage = message;
        }

        private void ShowSuccess(string message)
        {
            HasError = false;
            IsSuccess = true;
            StatusMessage = message;
        }
    }

    public sealed record SearchFieldOption(string Name, CatalogSearchField Value);
}
