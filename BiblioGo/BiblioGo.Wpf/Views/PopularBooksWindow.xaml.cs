using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Wpf.Navigation;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Переглянути популярні книги»: читач обирає період і бачить рейтинг книг за кількістю видач.
    // Рейтинг оновлюється одразу при зміні періоду чи кількості; подвійний клік відкриває інформацію про книгу
    public partial class PopularBooksWindow : Window
    {
        private static readonly PeriodOption[] PeriodOptions =
        [
            new("За весь час", PopularBooksPeriod.AllTime),
            new("За останній місяць", PopularBooksPeriod.LastMonth),
            new("За останні 3 місяці", PopularBooksPeriod.LastThreeMonths),
            new("За останній рік", PopularBooksPeriod.LastYear)
        ];

        private static readonly int[] TopOptions = [5, 10, 20, 50];

        private readonly BookCatalogService _bookCatalogService;

        // Поки вікно заповнює випадайки, їхні SelectionChanged не повинні запускати завантаження
        private bool _isInitialized;

        // Номер останнього запиту: відповідь на старіший запит (якщо фільтр встигли змінити) ігноруємо
        private int _requestVersion;

        public PopularBooksWindow(BookCatalogService bookCatalogService, IBookDetailsNavigator bookDetailsNavigator)
        {
            _bookCatalogService = bookCatalogService;
            OpenBookCommand = new RelayCommand<PopularBookDto>(
                book => bookDetailsNavigator.ShowBookDetails(book!.BookId),
                book => book is not null);
            InitializeComponent();
        }

        // Прив'язана до таблиці через behaviors:DataGridRowActivation.Command
        public IRelayCommand<PopularBookDto> OpenBookCommand { get; }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            PeriodComboBox.ItemsSource = PeriodOptions;
            PeriodComboBox.SelectedIndex = 0;
            TopComboBox.ItemsSource = TopOptions;
            TopComboBox.SelectedItem = 10;
            _isInitialized = true;

            await LoadPopularBooksAsync();
        }

        private async void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitialized)
            {
                await LoadPopularBooksAsync();
            }
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadPopularBooksAsync();
        }

        private async Task LoadPopularBooksAsync()
        {
            var requestVersion = ++_requestVersion;
            ShowInfo("Завантаження...");

            var query = new GetPopularBooksQuery
            {
                Period = PeriodComboBox.SelectedValue is PopularBooksPeriod period ? period : PopularBooksPeriod.AllTime,
                Top = TopComboBox.SelectedItem is int top ? top : 0
            };

            var result = await _bookCatalogService.GetPopularBooksAsync(query);

            if (requestVersion != _requestVersion)
            {
                return;
            }

            if (result.IsFailure)
            {
                BooksDataGrid.ItemsSource = null;
                ShowError(result.Error);
                return;
            }

            BooksDataGrid.Tag = "За цей період книг ще не видавали";
            BooksDataGrid.ItemsSource = result.Value;
            ShowInfo(string.Empty);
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

        private sealed record PeriodOption(string Name, PopularBooksPeriod Value);
    }
}
