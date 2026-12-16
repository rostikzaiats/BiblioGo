using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BiblioGo.Wpf.ViewModels;

namespace BiblioGo.Wpf.Views
{
    // Вкладка «Усі книги». Уся логіка у CatalogViewModel; тут лише події таблиці,
    // які не мають команд: клік по заголовку (сортування) і подвійний клік по рядку
    public partial class BookCatalogView : UserControl
    {
        private readonly CatalogViewModel _viewModel;

        public BookCatalogView(CatalogViewModel viewModel)
        {
            _viewModel = viewModel;
            InitializeComponent();
            DataContext = viewModel;
        }

        public Task RefreshAsync() => _viewModel.RefreshAsync();

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await _viewModel.LoadCommand.ExecuteAsync(null);
            ShowSortArrow();
        }

        // Таблиця сама не сортує (вона бачить лише поточну сторінку) — передаємо колонку у ViewModel
        private async void BooksDataGrid_Sorting(object sender, DataGridSortingEventArgs e)
        {
            e.Handled = true;
            await _viewModel.SortCommand.ExecuteAsync(e.Column.SortMemberPath);
            ShowSortArrow();
        }

        // Стрілка в заголовку колонки, за якою відсортовано (шаблон заголовка показує її через Trigger на SortDirection)
        private void ShowSortArrow()
        {
            foreach (var column in BooksDataGrid.Columns)
            {
                column.SortDirection = column.SortMemberPath == _viewModel.SortColumn
                    ? (_viewModel.SortDescending ? ListSortDirection.Descending : ListSortDirection.Ascending)
                    : null;
            }
        }

        private async void BooksDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // Подвійний клік по кнопці-іконці чи заголовку не відкриває книгу
            if (FindParent<Button>(e.OriginalSource as DependencyObject) is not null)
            {
                return;
            }

            if (FindParent<DataGridRow>(e.OriginalSource as DependencyObject) is { Item: var item })
            {
                await _viewModel.OpenBookCommand.ExecuteAsync(item);
            }
        }

        private static T? FindParent<T>(DependencyObject? element)
            where T : DependencyObject
        {
            while (element is not null and not T)
            {
                element = element is Visual or System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(element)
                    : LogicalTreeHelper.GetParent(element);
            }

            return element as T;
        }
    }
}
