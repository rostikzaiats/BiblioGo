using System.Windows;
using System.Windows.Controls;
using BiblioGo.Wpf.ViewModels;

namespace BiblioGo.Wpf.Views
{
    // Розділ «Видачі». Уся логіка у LoansViewModel, контрол лише встановлює DataContext
    public partial class LoansView : UserControl
    {
        private readonly LoansViewModel _viewModel;

        public LoansView(LoansViewModel viewModel)
        {
            _viewModel = viewModel;
            InitializeComponent();
            DataContext = viewModel;
        }

        // Loaded приходить щоразу, коли розділ відкривають знову, тож таблиця завжди свіжа
        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            await _viewModel.LoadCommand.ExecuteAsync(null);
        }
    }
}
