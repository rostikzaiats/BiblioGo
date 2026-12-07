using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Lookups.Services;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Переглянути інформацію про книгу»: обираємо книгу з випадайки, сервіс повертає опис і наявність.
    // Інформація з'являється одразу після вибору книги; вікно можна відкрити й з уже обраною книгою (InitialBookId)
    public partial class BookDetailsWindow : Window
    {
        private readonly BookCatalogService _bookCatalogService;
        private readonly LookupService _lookupService;

        // Номер останнього запиту: відповідь на старіший запит (якщо книгу встигли змінити) ігноруємо
        private int _requestVersion;

        public BookDetailsWindow(BookCatalogService bookCatalogService, LookupService lookupService)
        {
            _bookCatalogService = bookCatalogService;
            _lookupService = lookupService;
            InitializeComponent();
        }

        // Книга, яку показати одразу після відкриття (наприклад, подвійний клік у каталозі)
        public int? InitialBookId { get; set; }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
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

            // Вибір книги сам запускає завантаження інформації (BookComboBox_SelectionChanged)
            if (InitialBookId is int bookId)
            {
                BookComboBox.SelectedValue = bookId;
            }
        }

        private async void BookComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BookComboBox.SelectedValue is int bookId)
            {
                await LoadDetailsAsync(bookId);
            }
        }

        // Кнопка «Показати» оновлює інформацію (наприклад, кількість вільних примірників)
        private async void ShowButton_Click(object sender, RoutedEventArgs e)
        {
            // Нічого не обрано — 0, сервіс поверне помилку валідації «Оберіть книгу.»
            await LoadDetailsAsync(BookComboBox.SelectedValue is int bookId ? bookId : 0);
        }

        private async Task LoadDetailsAsync(int bookId)
        {
            var requestVersion = ++_requestVersion;
            ShowInfo("Завантаження...");

            var result = await _bookCatalogService.GetBookDetailsAsync(bookId);

            if (requestVersion != _requestVersion)
            {
                return;
            }

            if (result.IsFailure)
            {
                DetailsPanel.Visibility = Visibility.Collapsed;
                ShowError(result.Error);
                return;
            }

            ShowDetails(result.Value);
            ShowInfo(string.Empty);
        }

        private void ShowDetails(BookDetailsDto details)
        {
            TitleTextBlock.Text = details.Title;
            AuthorTextBlock.Text = details.Author;
            GenreYearTextBlock.Text = $"Жанр: {details.Genre}    Рік: {details.Year}";
            DescriptionTextBlock.Text = string.IsNullOrWhiteSpace(details.Description) ? "Опису немає." : details.Description;

            AvailabilityTextBlock.Text = details.AvailableCopies == 0
                ? $"Зараз вільних примірників немає (на руках у читачів: {details.IssuedCopies})."
                : $"Вільних примірників: {details.AvailableCopies}, на руках у читачів: {details.IssuedCopies}.";

            LibrariesDataGrid.ItemsSource = details.AvailableInLibraries;
            LibrariesDataGrid.Visibility = details.AvailableInLibraries.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

            DetailsPanel.Visibility = Visibility.Visible;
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
