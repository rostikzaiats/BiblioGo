using System.Windows;
using BiblioGo.Wpf.ViewModels;

namespace BiblioGo.Wpf.Views
{
    // Вікно юз кейсу «Переглянути книги, доступні в бібліотеці» (MVVM).
    // Уся логіка в LibraryBooksViewModel: вікно лише задає DataContext і при відкритті завантажує список бібліотек
    public partial class LibraryBooksWindow : Window
    {
        public LibraryBooksWindow(LibraryBooksViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += async (_, _) => await viewModel.LoadCommand.ExecuteAsync(null);
        }
    }
}
