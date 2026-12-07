using System.Windows;
using BiblioGo.Wpf.ViewModels;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Видалити / деактивувати філію».
    // Уся логіка у ViewModel, вікно лише встановлює DataContext
    public partial class DeactivateLibraryWindow : Window
    {
        private readonly DeactivateLibraryViewModel _viewModel;

        public DeactivateLibraryWindow(DeactivateLibraryViewModel viewModel)
        {
            _viewModel = viewModel;
            InitializeComponent();
            DataContext = viewModel;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await _viewModel.LoadCommand.ExecuteAsync(null);
        }
    }
}
