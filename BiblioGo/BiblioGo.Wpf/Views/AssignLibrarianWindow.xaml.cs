using System.Windows;
using BiblioGo.Wpf.ViewModels;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Прив'язати бібліотекаря до філії».
    // Уся логіка у ViewModel, вікно лише встановлює DataContext
    public partial class AssignLibrarianWindow : Window
    {
        private readonly AssignLibrarianViewModel _viewModel;

        public AssignLibrarianWindow(AssignLibrarianViewModel viewModel)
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
