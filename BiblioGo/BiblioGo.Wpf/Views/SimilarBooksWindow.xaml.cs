using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Wpf.Navigation;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Переглянути схожі книги»: читач обирає книгу і бачить інші книги того ж автора або жанру.
    // Схожі з'являються одразу після вибору книги; подвійний клік відкриває інформацію про книгу
    public partial class SimilarBooksWindow : Window
    {
        private const string SelectBookHint = "Оберіть книгу, яка сподобалась, і тут з'являться схожі на неї";

        private static readonly int[] TopOptions = [5, 10, 20];

        private readonly BookCatalogService _bookCatalogService;
        private readonly LookupService _lookupService;

        // Номер останнього запиту: відповідь на старіший запит (якщо книгу встигли змінити) ігноруємо
        private int _requestVersion;

        public SimilarBooksWindow(
            BookCatalogService bookCatalogService,
            LookupService lookupService,
            IBookDetailsNavigator bookDetailsNavigator)
        {
            _bookCatalogService = bookCatalogService;
            _lookupService = lookupService;
            OpenBookCommand = new RelayCommand<SimilarBookDto>(
                book => bookDetailsNavigator.ShowBookDetails(book!.BookId),
                book => book is not null);
            InitializeComponent();
        }

        // Прив'язана до таблиці через behaviors:DataGridRowActivation.Command
        public IRelayCommand<SimilarBookDto> OpenBookCommand { get; }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            TopComboBox.ItemsSource = TopOptions;
            TopComboBox.SelectedItem = 10;
            BooksDataGrid.Tag = SelectBookHint;

            ShowButton.IsEnabled = false;
            ShowInfo("Завантаження списку книг...");

            var booksResult = await _lookupService.GetBooksAsync();
            if (booksResult.IsFailure)
            {
                ShowError(booksResult.Error);
                return;
            }

            BookComboBox.ItemsSource = booksResult.Value;
            ShowInfo(booksResult.Value.Count == 0 ? "У каталозі ще немає книг." : string.Empty);
            ShowButton.IsEnabled = true;
        }

        // Змінили книгу чи кількість — одразу показуємо схожі (якщо книгу вже обрано)
        private async void Selection_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (BookComboBox.SelectedValue is int)
            {
                await LoadSimilarBooksAsync();
            }
        }

        private async void ShowButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadSimilarBooksAsync();
        }

        private async Task LoadSimilarBooksAsync()
        {
            // Нічого не обрано — 0, сервіс поверне помилку валідації «Оберіть книгу.»
            var query = new GetSimilarBooksQuery
            {
                BookId = BookComboBox.SelectedValue is int bookId ? bookId : 0,
                Top = TopComboBox.SelectedItem is int top ? top : 0
            };

            var requestVersion = ++_requestVersion;
            ShowInfo("Пошук схожих книг...");

            var result = await _bookCatalogService.GetSimilarBooksAsync(query);

            if (requestVersion != _requestVersion)
            {
                return;
            }

            if (result.IsFailure)
            {
                BooksDataGrid.ItemsSource = null;
                BooksDataGrid.Tag = SelectBookHint;
                ShowError(result.Error);
                return;
            }

            BooksDataGrid.Tag = "Схожих книг у каталозі поки немає";
            BooksDataGrid.ItemsSource = result.Value;
            ShowInfo(result.Value.Count == 0 ? string.Empty : $"Знайдено схожих книг: {result.Value.Count}");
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
    }
}
