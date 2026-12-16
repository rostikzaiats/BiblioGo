using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Wpf.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel вкладки «Популярні»: рейтинг книг за кількістю видач за обраний період.
    // Зміна періоду чи кількості одразу оновлює таблицю; іконка «ока» відкриває інформацію про книгу
    public partial class PopularBooksViewModel : ObservableObject
    {
        private readonly BookCatalogService _bookCatalogService;
        private readonly IDialogService _dialogs;
        private bool _isLoaded;

        public PopularBooksViewModel(BookCatalogService bookCatalogService, IDialogService dialogs)
        {
            _bookCatalogService = bookCatalogService;
            _dialogs = dialogs;
            _selectedPeriod = Periods[0];
        }

        public IReadOnlyList<PeriodOption> Periods { get; } =
        [
            new("За весь час", PopularBooksPeriod.AllTime),
            new("За останній місяць", PopularBooksPeriod.LastMonth),
            new("За останні 3 місяці", PopularBooksPeriod.LastThreeMonths),
            new("За останній рік", PopularBooksPeriod.LastYear)
        ];

        public IReadOnlyList<int> TopOptions { get; } = [5, 10, 20, 50];

        [ObservableProperty]
        private PeriodOption _selectedPeriod;

        [ObservableProperty]
        private int _selectedTop = 10;

        [ObservableProperty]
        private IReadOnlyList<PopularBookDto> _books = [];

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _hasError;

        partial void OnSelectedPeriodChanged(PeriodOption value) => ReloadIfLoaded();

        partial void OnSelectedTopChanged(int value) => ReloadIfLoaded();

        private async void ReloadIfLoaded()
        {
            if (_isLoaded)
            {
                await LoadBooksAsync();
            }
        }

        // Вкладку відкрили: щоразу показуємо свіжий рейтинг (за цей час могли видати книги)
        [RelayCommand]
        private async Task LoadAsync()
        {
            _isLoaded = true;
            await LoadBooksAsync();
        }

        [RelayCommand]
        private void ShowDetails(PopularBookDto? book)
        {
            if (book is not null)
            {
                _dialogs.ShowBookDetails(book.BookId);
            }
        }

        private async Task LoadBooksAsync()
        {
            HasError = false;
            StatusMessage = "Завантаження...";

            var result = await _bookCatalogService.GetPopularBooksAsync(new GetPopularBooksQuery
            {
                Period = SelectedPeriod.Value,
                Top = SelectedTop
            });

            if (result.IsFailure)
            {
                Books = [];
                HasError = true;
                StatusMessage = result.Error;
                return;
            }

            Books = result.Value;
            StatusMessage = Books.Count == 0 ? "За цей період книги ще не видавали." : string.Empty;
        }
    }

    public sealed record PeriodOption(string Name, PopularBooksPeriod Value);
}
