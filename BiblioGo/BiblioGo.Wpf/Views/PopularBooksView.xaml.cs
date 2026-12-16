using System.Windows;
using System.Windows.Controls;
using BiblioGo.Wpf.ViewModels;

namespace BiblioGo.Wpf.Views
{
    // Вкладка «Популярні». Уся логіка у PopularBooksViewModel, контрол лише встановлює DataContext
    public partial class PopularBooksView : UserControl
    {
        private readonly PopularBooksViewModel _viewModel;

        public PopularBooksView(PopularBooksViewModel viewModel)
        {
            _viewModel = viewModel;
            InitializeComponent();
            DataContext = viewModel;
        }

        // Loaded приходить щоразу, коли вкладку відкривають знову, тож рейтинг завжди свіжий
        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await _viewModel.LoadCommand.ExecuteAsync(null);
        }
    }
}
