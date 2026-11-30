using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Lookups.Dtos;
using BiblioGo.Application.Lookups.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel вікна «Книги, доступні в бібліотеці»: читач обирає філію і бачить,
    // які книги там можна взяти зараз і скільки вільних примірників. Вікно лише прив'язується до неї
    public partial class LibraryBooksViewModel : ObservableObject
    {
        private readonly BookCatalogService _bookCatalogService;
        private readonly LookupService _lookupService;

        public LibraryBooksViewModel(BookCatalogService bookCatalogService, LookupService lookupService)
        {
            _bookCatalogService = bookCatalogService;
            _lookupService = lookupService;
        }

        [ObservableProperty]
        private IReadOnlyList<LookupItemDto> _libraries = [];

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ShowBooksCommand))]
        private LookupItemDto? _selectedLibrary;

        [ObservableProperty]
        private IReadOnlyList<LibraryBookDto> _books = [];

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        // true — StatusMessage показується червоним як помилка
        [ObservableProperty]
        private bool _hasError;

        // Обрано іншу бібліотеку: ховаємо книги попередньої, щоб їх не сплутати
        partial void OnSelectedLibraryChanged(LookupItemDto? value)
        {
            Books = [];
            ShowInfo(string.Empty);
        }

        [RelayCommand]
        private async Task LoadAsync()
        {
            ShowInfo("Завантаження списку бібліотек...");

            var result = await _lookupService.GetLibrariesAsync();
            if (result.IsFailure)
            {
                ShowError(result.Error);
                return;
            }

            Libraries = result.Value;
            ShowInfo(Libraries.Count == 0 ? "У мережі ще немає бібліотек." : string.Empty);
        }

        private bool CanShowBooks()
        {
            return SelectedLibrary is not null;
        }

        // Поки команда виконується, кнопка неактивна (AsyncRelayCommand не запускає її вдруге)
        [RelayCommand(CanExecute = nameof(CanShowBooks))]
        private async Task ShowBooksAsync()
        {
            ShowInfo("Пошук книг...");

            var query = new GetLibraryBooksQuery { LibraryId = SelectedLibrary?.Id ?? 0 };
            var result = await _bookCatalogService.GetAvailableBooksInLibraryAsync(query);

            if (result.IsFailure)
            {
                Books = [];
                ShowError(result.Error);
                return;
            }

            Books = result.Value;
            ShowInfo(Books.Count == 0
                ? "Зараз у цій бібліотеці немає вільних книг."
                : $"Книг, які можна взяти: {Books.Count}, вільних примірників: {Books.Sum(book => book.AvailableCopies)}");
        }

        private void ShowInfo(string message)
        {
            HasError = false;
            StatusMessage = message;
        }

        private void ShowError(string message)
        {
            HasError = true;
            StatusMessage = message;
        }
    }
}
