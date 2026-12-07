using System.Windows;
using BiblioGo.Wpf.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BiblioGo.Wpf.Navigation
{
    // Відкриває нове вікно «Інформація про книгу» з уже обраною книгою.
    // Власник — вікно, з якого відкрили (активне), тож нове вікно з'являється над ним
    public sealed class BookDetailsNavigator : IBookDetailsNavigator
    {
        private readonly IServiceProvider _serviceProvider;

        public BookDetailsNavigator(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public void ShowBookDetails(int bookId)
        {
            var application = System.Windows.Application.Current;
            var window = _serviceProvider.GetRequiredService<BookDetailsWindow>();

            window.Owner = application.Windows.OfType<Window>().FirstOrDefault(openWindow => openWindow.IsActive)
                ?? application.MainWindow;
            window.InitialBookId = bookId;
            window.Show();
        }
    }
}
