using BiblioGo.Application.Books.Commands;
using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Lookups.Dtos;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Domain.Enums;
using BiblioGo.Wpf.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel вікна «Примірники книги» (відкривається з каталогу кліком по книзі).
    // Об'єднує колишні вікна «Залишки», «Примірники», «Списати примірник»: зверху лічильники,
    // нижче таблиця примірників з фільтрами філії та статусу, дії над примірником — іконки в рядку
    public partial class BookCopiesViewModel : ObservableObject
    {
        public const string AllLibraries = "Усі бібліотеки";

        private readonly BookCopyService _bookCopyService;
        private readonly LookupService _lookupService;
        private readonly IDialogService _dialogs;
        private bool _isLoaded;

        public BookCopiesViewModel(BookCopyService bookCopyService, LookupService lookupService, IDialogService dialogs)
        {
            _bookCopyService = bookCopyService;
            _lookupService = lookupService;
            _dialogs = dialogs;
            _selectedStatus = Statuses[0];
        }

        // Книга, примірники якої показуємо; задає каталог перед відкриттям вікна
        public int BookId { get; set; }

        public IReadOnlyList<CopyStatusOption> Statuses { get; } =
        [
            new("Усі статуси", null),
            new("Доступний", BookCopyStatus.Available),
            new("Виданий", BookCopyStatus.Issued),
            new("Списаний", BookCopyStatus.WrittenOff)
        ];

        [ObservableProperty]
        private CopyStatusOption _selectedStatus;

        [ObservableProperty]
        private IReadOnlyList<LookupItemDto> _libraries = [new() { Id = 0, Name = AllLibraries }];

        [ObservableProperty]
        private LookupItemDto? _selectedLibrary;

        [ObservableProperty]
        private string _title = "Примірники книги";

        [ObservableProperty]
        private string _author = string.Empty;

        [ObservableProperty]
        private int _totalCopies;

        [ObservableProperty]
        private int _availableCopies;

        [ObservableProperty]
        private int _issuedCopies;

        [ObservableProperty]
        private int _writtenOffCopies;

        [ObservableProperty]
        private IReadOnlyList<CopyRow> _copies = [];

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _hasError;

        [ObservableProperty]
        private bool _isSuccess;

        partial void OnSelectedStatusChanged(CopyStatusOption value) => ReloadIfLoaded();

        partial void OnSelectedLibraryChanged(LookupItemDto? value) => ReloadIfLoaded();

        private async void ReloadIfLoaded()
        {
            if (_isLoaded)
            {
                await ReloadAsync();
            }
        }

        [RelayCommand]
        private async Task LoadAsync()
        {
            ShowInfo("Завантаження...");

            var librariesResult = await _lookupService.GetLibrariesAsync();
            if (librariesResult.IsFailure)
            {
                ShowError(librariesResult.Error);
                return;
            }

            Libraries = new[] { new LookupItemDto { Id = 0, Name = AllLibraries } }.Concat(librariesResult.Value).ToList();
            SelectedLibrary = Libraries[0];
            _isLoaded = true;

            await ReloadAsync();
        }

        // Лічильники і таблиця для обраної філії (лічильники — без урахування фільтра статусу)
        public async Task ReloadAsync()
        {
            int? libraryId = SelectedLibrary is { Id: > 0 } library ? library.Id : null;

            var stockResult = await _bookCopyService.GetStockAsync(new GetBookStockQuery { BookId = BookId, LibraryId = libraryId });
            if (stockResult.IsFailure)
            {
                ShowError(stockResult.Error);
                return;
            }

            var stock = stockResult.Value;
            Title = stock.Title;
            Author = stock.Author;
            TotalCopies = stock.TotalCopies;
            AvailableCopies = stock.AvailableCopies;
            IssuedCopies = stock.IssuedCopies;
            WrittenOffCopies = stock.WrittenOffCopies;

            var copiesResult = await _bookCopyService.GetCopiesAsync(new GetBookCopiesQuery
            {
                BookId = BookId,
                LibraryId = libraryId,
                Status = SelectedStatus.Value
            });
            if (copiesResult.IsFailure)
            {
                Copies = [];
                ShowError(copiesResult.Error);
                return;
            }

            Copies = copiesResult.Value.Select(copy => new CopyRow(copy)).ToList();
            ShowInfo(Copies.Count == 0 ? "Примірників не знайдено." : string.Empty);
        }

        [RelayCommand]
        private async Task AddCopiesAsync()
        {
            _dialogs.ShowAddBookCopies(BookId);
            await ReloadAsync();
        }

        [RelayCommand]
        private async Task ChangeStatusAsync(CopyRow? copy)
        {
            if (copy is null)
            {
                return;
            }

            _dialogs.ShowChangeCopyStatus(copy.InventoryNumber);
            await ReloadAsync();
        }

        [RelayCommand]
        private async Task WriteOffAsync(CopyRow? copy)
        {
            if (copy is null)
            {
                return;
            }

            var confirmed = _dialogs.Confirm(
                "Списати примірник",
                $"Списати примірник №{copy.InventoryNumber} ({copy.LibraryName})?\n\nСписаний примірник більше не можна буде видати читачу.");
            if (!confirmed)
            {
                return;
            }

            var result = await _bookCopyService.WriteOffAsync(new WriteOffBookCopyCommand { BookCopyId = copy.BookCopyId });
            if (result.IsFailure)
            {
                ShowError(result.Error);
                return;
            }

            await ReloadAsync();
            ShowSuccess($"Примірник №{copy.InventoryNumber} списано.");
        }

        private void ShowInfo(string message)
        {
            HasError = false;
            IsSuccess = false;
            StatusMessage = message;
        }

        private void ShowError(string message)
        {
            IsSuccess = false;
            HasError = true;
            StatusMessage = message;
        }

        private void ShowSuccess(string message)
        {
            HasError = false;
            IsSuccess = true;
            StatusMessage = message;
        }
    }

    public sealed record CopyStatusOption(string Name, BookCopyStatus? Value);

    // Рядок таблиці примірників: статус українською і чи можна списати (лише доступний примірник на полиці)
    public sealed class CopyRow
    {
        public CopyRow(BookCopyDto copy)
        {
            BookCopyId = copy.BookCopyId;
            InventoryNumber = copy.InventoryNumber;
            LibraryName = copy.LibraryName;
            Status = copy.Status;
        }

        public int BookCopyId { get; }

        public int InventoryNumber { get; }

        public string LibraryName { get; }

        public BookCopyStatus Status { get; }

        public string StatusText => Status switch
        {
            BookCopyStatus.Available => "Доступний",
            BookCopyStatus.Issued => "Виданий",
            BookCopyStatus.WrittenOff => "Списаний",
            _ => Status.ToString()
        };

        public bool CanWriteOff => Status == BookCopyStatus.Available;

        // Статус виданого примірника змінюється лише поверненням книги, тож іконку для нього ховаємо
        public bool CanChangeStatus => Status != BookCopyStatus.Issued;
    }
}
