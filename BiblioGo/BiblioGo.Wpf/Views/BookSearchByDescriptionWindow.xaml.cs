using System.Windows;
using BiblioGo.Wpf.ViewModels;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Знайти книгу за ключовим словом в описі» (MVVM).
    // Уся логіка в BookSearchByDescriptionViewModel: вікно лише задає DataContext
    public partial class BookSearchByDescriptionWindow : Window
    {
        public BookSearchByDescriptionWindow(BookSearchByDescriptionViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
