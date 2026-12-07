using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Domain.Entities;
using BiblioGo.Wpf.Navigation;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.Views
{
    // Юз кейс «Переглянути каталог книг»: каталог постійно показаний на головному екрані (розділ «Каталог»).
    // Жанр і сортування застосовуються одразу, рік — кнопкою «Показати» або Enter, «Скинути» повертає всі фільтри.
    // Подвійний клік або Enter на книзі відкриває інформацію про неї
    public partial class BookCatalogView : UserControl
    {
        private const int PageSize = 10;
        private const string AllGenres = "Усі жанри";

        private static readonly SortOption[] SortOptions =
        [
            new("За назвою", CatalogSortBy.Title),
            new("За автором", CatalogSortBy.Author),
            new("Спочатку новіші", CatalogSortBy.YearNewest),
            new("Спочатку старіші", CatalogSortBy.YearOldest)
        ];

        private readonly BookCatalogService _bookCatalogService;

        // Фільтри, з якими показано поточну сторінку: «Попередня»/«Наступна» гортають саме цей результат
        private GetCatalogQuery _appliedQuery = new() { PageSize = PageSize };
        private int _totalPages;
        private bool _isLoaded;

        // true, поки код сам змінює випадайки (заповнення, «Скинути») — тоді їхні SelectionChanged не завантажують каталог
        private bool _isUpdatingFilters;

        // Номер останнього запиту: відповідь на старіший запит (якщо фільтр встигли змінити) ігноруємо
        private int _requestVersion;

        public BookCatalogView(BookCatalogService bookCatalogService, IBookDetailsNavigator bookDetailsNavigator)
        {
            _bookCatalogService = bookCatalogService;
            OpenBookCommand = new RelayCommand<Book>(book => bookDetailsNavigator.ShowBookDetails(book!.Id), book => book is not null);
            InitializeComponent();
        }

        // Прив'язана до таблиці через behaviors:DataGridRowActivation.Command
        public IRelayCommand<Book> OpenBookCommand { get; }

        // Loaded спрацьовує щоразу, коли контрол знову потрапляє на екран, тому завантажуємо лише перший раз
        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (_isLoaded)
            {
                return;
            }

            _isLoaded = true;
            _isUpdatingFilters = true;
            SortComboBox.ItemsSource = SortOptions;
            SortComboBox.SelectedIndex = 0;
            GenreComboBox.ItemsSource = new[] { AllGenres };
            GenreComboBox.SelectedIndex = 0;
            _isUpdatingFilters = false;

            ShowInfo("Завантаження каталогу...");
            await LoadGenresAsync();
            await LoadPageAsync(CreateQueryFromFilters(pageNumber: 1));
        }

        // Оновити каталог із тими самими фільтрами і сторінкою (наприклад, після змін у фонді)
        public async Task RefreshAsync()
        {
            if (!_isLoaded)
            {
                return;
            }

            await LoadGenresAsync();
            await LoadPageAsync(_appliedQuery);

            // Книг стало менше і поточної сторінки вже немає — показуємо останню
            if (_totalPages > 0 && _appliedQuery.PageNumber > _totalPages)
            {
                await LoadPageAsync(WithPage(_appliedQuery, _totalPages));
            }
        }

        // Жанр чи сортування змінили — одразу показуємо першу сторінку з новими фільтрами
        private async void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded && !_isUpdatingFilters)
            {
                await LoadPageAsync(CreateQueryFromFilters(pageNumber: 1));
            }
        }

        private async void ShowButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadPageAsync(CreateQueryFromFilters(pageNumber: 1));
        }

        private async void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            _isUpdatingFilters = true;
            GenreComboBox.SelectedIndex = 0;
            SortComboBox.SelectedIndex = 0;
            YearTextBox.Text = string.Empty;
            _isUpdatingFilters = false;

            await LoadPageAsync(CreateQueryFromFilters(pageNumber: 1));
        }

        private async void PreviousPageButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadPageAsync(WithPage(_appliedQuery, _appliedQuery.PageNumber - 1));
        }

        private async void NextPageButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadPageAsync(WithPage(_appliedQuery, _appliedQuery.PageNumber + 1));
        }

        // Жанри для випадайки; обраний жанр лишається обраним, якщо він досі є в каталозі
        private async Task LoadGenresAsync()
        {
            var selectedGenre = GenreComboBox.SelectedIndex > 0 ? GenreComboBox.SelectedItem as string : null;

            var genresResult = await _bookCatalogService.GetGenresAsync();
            if (genresResult.IsFailure)
            {
                ShowError(genresResult.Error);
                return;
            }

            var genres = new[] { AllGenres }.Concat(genresResult.Value).ToList();

            _isUpdatingFilters = true;
            GenreComboBox.ItemsSource = genres;
            GenreComboBox.SelectedIndex = selectedGenre is not null && genres.Contains(selectedGenre)
                ? genres.IndexOf(selectedGenre)
                : 0;
            _isUpdatingFilters = false;
        }

        private GetCatalogQuery CreateQueryFromFilters(int pageNumber)
        {
            return new GetCatalogQuery
            {
                Genre = GenreComboBox.SelectedIndex > 0 ? GenreComboBox.SelectedItem as string : null,
                Year = YearTextBox.Text,
                SortBy = SortComboBox.SelectedValue is CatalogSortBy sortBy ? sortBy : CatalogSortBy.Title,
                PageNumber = pageNumber,
                PageSize = PageSize
            };
        }

        private static GetCatalogQuery WithPage(GetCatalogQuery query, int pageNumber)
        {
            return new GetCatalogQuery
            {
                Genre = query.Genre,
                Year = query.Year,
                SortBy = query.SortBy,
                PageNumber = pageNumber,
                PageSize = query.PageSize
            };
        }

        private async Task LoadPageAsync(GetCatalogQuery query)
        {
            var requestVersion = ++_requestVersion;
            SetPagingEnabled(false);
            ShowInfo("Завантаження...");

            var result = await _bookCatalogService.GetCatalogAsync(query);

            if (requestVersion != _requestVersion)
            {
                return;
            }

            if (result.IsFailure)
            {
                // Помилка валідації: попередня сторінка лишається на екрані
                SetPagingEnabled(true);
                ShowError(result.Error);
                return;
            }

            var page = result.Value;
            _appliedQuery = query;
            _totalPages = page.TotalPages;
            SetPagingEnabled(true);

            // Нічого не знайдено — повідомлення з'являється прямо в таблиці (порожній стан)
            BooksDataGrid.Tag = "Книг за цими умовами не знайдено. Змініть фільтри або натисніть «Скинути»";
            BooksDataGrid.ItemsSource = page.Books;
            PageTextBlock.Text = page.TotalCount == 0
                ? string.Empty
                : $"Сторінка {page.PageNumber} з {page.TotalPages} · усього книг: {page.TotalCount}";
            ShowInfo(string.Empty);
        }

        private void SetPagingEnabled(bool isEnabled)
        {
            ShowButton.IsEnabled = isEnabled;
            PreviousPageButton.IsEnabled = isEnabled && _appliedQuery.PageNumber > 1 && _totalPages > 0;
            NextPageButton.IsEnabled = isEnabled && _appliedQuery.PageNumber < _totalPages;
        }

        private void ShowInfo(string message)
        {
            StatusTextBlock.Foreground = (Brush)FindResource("TextSecondaryBrush");
            StatusTextBlock.Text = message;
        }

        private void ShowError(string message)
        {
            StatusTextBlock.Foreground = (Brush)FindResource("ErrorBrush");
            StatusTextBlock.Text = message;
        }

        private sealed record SortOption(string Name, CatalogSortBy Value);
    }
}
