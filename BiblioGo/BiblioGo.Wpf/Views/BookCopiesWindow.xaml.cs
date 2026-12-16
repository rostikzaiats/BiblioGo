using System.Windows;
using BiblioGo.Wpf.ViewModels;

namespace BiblioGo.Wpf.Views
{
    // Вікно «Примірники книги». Уся логіка у BookCopiesViewModel, вікно лише встановлює DataContext
    public partial class BookCopiesWindow : Window
    {
        private readonly BookCopiesViewModel _viewModel;

        public BookCopiesWindow(BookCopiesViewModel viewModel)
        {
            _viewModel = viewModel;
            InitializeComponent();
            DataContext = viewModel;
        }

        // Книга, примірники якої показуємо (задає каталог)
        public int BookId
        {
            get => _viewModel.BookId;
            set => _viewModel.BookId = value;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await _viewModel.LoadCommand.ExecuteAsync(null);
        }
    }
}
