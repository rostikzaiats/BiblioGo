using System.Windows;
using System.Windows.Media;
using BiblioGo.Application.Books.Services;
using BiblioGo.Domain.Entities;
using BiblioGo.Wpf.Navigation;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Знайти книгу за автором»: кнопка викликає сервіс, сервіс — репозиторій.
    // Подвійний клік або Enter на книзі відкриває інформацію про неї
    public partial class BookSearchByAuthorWindow : Window
    {
        private const string SearchHint = "Введіть ім'я або прізвище автора і натисніть «Знайти»";

        private readonly BookCatalogService _bookCatalogService;

        public BookSearchByAuthorWindow(BookCatalogService bookCatalogService, IBookDetailsNavigator bookDetailsNavigator)
        {
            _bookCatalogService = bookCatalogService;
            OpenBookCommand = new RelayCommand<Book>(book => bookDetailsNavigator.ShowBookDetails(book!.Id), book => book is not null);
            InitializeComponent();
            BooksDataGrid.Tag = SearchHint;
        }

        // Прив'язана до таблиці через behaviors:DataGridRowActivation.Command
        public IRelayCommand<Book> OpenBookCommand { get; }

        private async void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchButton.IsEnabled = false;
            ShowInfo("Пошук...");

            var result = await _bookCatalogService.SearchByAuthorAsync(AuthorTextBox.Text);

            SearchButton.IsEnabled = true;

            if (result.IsFailure)
            {
                // Помилка валідації: показуємо її текст користувачу
                BooksDataGrid.ItemsSource = null;
                BooksDataGrid.Tag = SearchHint;
                ShowError(result.Error);
                return;
            }

            var books = result.Value;
            // Нічого не знайдено — повідомлення з'являється прямо в таблиці (порожній стан)
            BooksDataGrid.Tag = "Книг цього автора не знайдено. Спробуйте інше ім'я";
            BooksDataGrid.ItemsSource = books;
            ShowInfo(books.Count == 0 ? string.Empty : $"Знайдено книг: {books.Count}");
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
