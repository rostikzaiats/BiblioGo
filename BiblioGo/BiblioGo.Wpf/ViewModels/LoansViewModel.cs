using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Loans.Dtos;
using BiblioGo.Application.Loans.Queries;
using BiblioGo.Application.Loans.Services;
using BiblioGo.Application.Lookups.Dtos;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Domain.Enums;
using BiblioGo.Wpf.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel розділу «Видачі»: одна велика таблиця замість окремих вікон журналу, видачі, повернення і перевірки.
    // Бібліотекар бачить журнал позик філії і робить усе іконками в рядку (перевірити, видати, повернути,
    // змінити статус примірника); читач і адміністратор — свої позики. Бібліотекар може перемкнутися на свої позики
    public partial class LoansViewModel : ObservableObject
    {
        public const int PageSize = 10;

        private readonly LoanService _loanService;
        private readonly LookupService _lookupService;
        private readonly ICurrentUserSession _session;
        private readonly IDialogService _dialogs;

        // Фільтри, з якими показано поточну сторінку журналу: гортання сторінок працює саме з ними
        private GetLoanJournalQuery _appliedQuery = new() { PageSize = PageSize };
        private bool _isLoaded;
        private bool _isUpdatingFilters;

        public LoansViewModel(LoanService loanService, LookupService lookupService, ICurrentUserSession session, IDialogService dialogs)
        {
            _loanService = loanService;
            _lookupService = lookupService;
            _session = session;
            _dialogs = dialogs;

            // Журнал філії сервіс показує лише бібліотекарю
            IsLibrarian = session.User?.Role == UserRole.Librarian;
            _isJournalMode = IsLibrarian;
            _selectedStatus = Statuses[0];
        }

        public bool IsLibrarian { get; }

        public IReadOnlyList<LoanStatusOption> Statuses { get; } =
        [
            new("Усі статуси", null),
            new("Очікує підтвердження", LoanStatus.Requested),
            new("Видано", LoanStatus.Issued),
            new("Повернено", LoanStatus.Returned)
        ];

        // true — журнал позик філії, false — позики поточного користувача
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsMyLoansMode))]
        private bool _isJournalMode;

        public bool IsMyLoansMode
        {
            get => !IsJournalMode;
            set => IsJournalMode = !value;
        }

        [ObservableProperty]
        private LoanStatusOption _selectedStatus;

        [ObservableProperty]
        private IReadOnlyList<LookupItemDto> _libraries = [];

        [ObservableProperty]
        private LookupItemDto? _selectedLibrary;

        [ObservableProperty]
        private DateTime? _dateFrom;

        [ObservableProperty]
        private DateTime? _dateTo;

        [ObservableProperty]
        private IReadOnlyList<JournalRow> _journalLoans = [];

        [ObservableProperty]
        private IReadOnlyList<MyLoanRow> _myLoans = [];

        [ObservableProperty]
        private string _pageText = string.Empty;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _hasError;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
        private int _pageNumber = 1;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
        private int _totalPages;

        partial void OnIsJournalModeChanged(bool value) => ReloadIfLoaded();

        partial void OnSelectedStatusChanged(LoanStatusOption value) => ReloadIfLoaded();

        partial void OnSelectedLibraryChanged(LookupItemDto? value) => ReloadIfLoaded();

        partial void OnDateFromChanged(DateTime? value) => ReloadIfLoaded();

        partial void OnDateToChanged(DateTime? value) => ReloadIfLoaded();

        private async void ReloadIfLoaded()
        {
            if (_isLoaded && !_isUpdatingFilters)
            {
                await ReloadAsync(pageNumber: 1);
            }
        }

        [RelayCommand]
        private async Task LoadAsync()
        {
            if (_session.User is null)
            {
                ShowError("Спочатку увійдіть у систему.");
                return;
            }

            if (!_isLoaded && IsLibrarian)
            {
                ShowInfo("Завантаження філій...");
                var librariesResult = await _lookupService.GetLibrariesAsync();
                if (librariesResult.IsFailure)
                {
                    ShowError(librariesResult.Error);
                    return;
                }

                _isUpdatingFilters = true;
                Libraries = librariesResult.Value;
                SelectedLibrary = Libraries.FirstOrDefault();
                _isUpdatingFilters = false;
            }

            _isLoaded = true;
            await ReloadAsync(IsJournalMode ? _appliedQuery.PageNumber : 1);
        }

        // Скинути статус і дати
        [RelayCommand]
        private async Task ClearFiltersAsync()
        {
            _isUpdatingFilters = true;
            SelectedStatus = Statuses[0];
            DateFrom = null;
            DateTo = null;
            _isUpdatingFilters = false;

            await ReloadAsync(pageNumber: 1);
        }

        private bool CanGoPrevious() => PageNumber > 1;

        private bool CanGoNext() => PageNumber < TotalPages;

        [RelayCommand(CanExecute = nameof(CanGoPrevious))]
        private async Task PreviousPageAsync() => await ReloadAsync(PageNumber - 1);

        [RelayCommand(CanExecute = nameof(CanGoNext))]
        private async Task NextPageAsync() => await ReloadAsync(PageNumber + 1);

        // ---------- Дії (іконки в рядку і кнопка над таблицею) ----------

        [RelayCommand]
        private async Task NewRequestAsync()
        {
            _dialogs.ShowLoanRequest(null);
            await ReloadAsync(PageNumber);
        }

        [RelayCommand]
        private async Task CheckAvailabilityAsync(JournalRow? loan)
        {
            if (loan is not null)
            {
                _dialogs.ShowCheckCopyAvailability(loan.LoanId);
                await ReloadAsync(PageNumber);
            }
        }

        [RelayCommand]
        private async Task ConfirmIssueAsync(JournalRow? loan)
        {
            if (loan is not null)
            {
                _dialogs.ShowConfirmLoanIssue(loan.LoanId);
                await ReloadAsync(PageNumber);
            }
        }

        [RelayCommand]
        private async Task ReturnBookAsync(JournalRow? loan)
        {
            if (loan is not null)
            {
                _dialogs.ShowReturnBook(loan.LoanId);
                await ReloadAsync(PageNumber);
            }
        }

        [RelayCommand]
        private async Task ChangeCopyStatusAsync(JournalRow? loan)
        {
            if (loan is not null)
            {
                _dialogs.ShowChangeCopyStatus(loan.InventoryNumber);
                await ReloadAsync(PageNumber);
            }
        }

        // ---------- Завантаження ----------

        private async Task ReloadAsync(int pageNumber)
        {
            if (IsJournalMode)
            {
                await LoadJournalAsync(Math.Max(pageNumber, 1));
            }
            else
            {
                await LoadMyLoansAsync();
            }
        }

        private async Task LoadJournalAsync(int pageNumber)
        {
            var query = new GetLoanJournalQuery
            {
                LibrarianId = _session.User?.UserId ?? 0,
                LibraryId = SelectedLibrary?.Id ?? 0,
                Status = SelectedStatus.Value,
                DateFrom = DateFrom,
                DateTo = DateTo,
                PageNumber = pageNumber,
                PageSize = PageSize
            };

            ShowInfo("Завантаження...");
            var result = await _loanService.GetLoanJournalAsync(query);
            if (result.IsFailure)
            {
                // Помилка валідації (наприклад, «від» пізніше за «до»): попередня сторінка лишається на екрані
                ShowError(result.Error);
                return;
            }

            var page = result.Value;

            // Після видачі/повернення останній рядок сторінки міг зникнути з фільтра — показуємо останню сторінку
            if (page.TotalPages > 0 && pageNumber > page.TotalPages)
            {
                await LoadJournalAsync(page.TotalPages);
                return;
            }

            _appliedQuery = query;
            JournalLoans = page.Loans.Select(loan => new JournalRow(loan)).ToList();
            TotalPages = page.TotalPages;
            PageNumber = page.PageNumber;
            PageText = page.TotalCount == 0
                ? string.Empty
                : $"Сторінка {page.PageNumber} з {page.TotalPages} · усього позик: {page.TotalCount}";
            ShowInfo(page.TotalCount == 0 ? "Позик за цими умовами не знайдено." : string.Empty);
        }

        private async Task LoadMyLoansAsync()
        {
            ShowInfo("Завантаження...");
            var result = await _loanService.GetUserLoansAsync(new GetUserLoansQuery
            {
                UserId = _session.User?.UserId ?? 0,
                Status = SelectedStatus.Value
            });
            if (result.IsFailure)
            {
                MyLoans = [];
                ShowError(result.Error);
                return;
            }

            MyLoans = result.Value.Select(loan => new MyLoanRow(loan)).ToList();
            PageText = string.Empty;
            TotalPages = 0;
            PageNumber = 1;
            ShowInfo(MyLoans.Count == 0 ? "Позик поки немає. Оберіть книгу в каталозі й подайте заявку." : string.Empty);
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

        public static string GetStatusText(LoanStatus status) => status switch
        {
            LoanStatus.Requested => "Очікує підтвердження",
            LoanStatus.Issued => "Видано",
            LoanStatus.Returned => "Повернено",
            _ => status.ToString()
        };

        public static string FormatDate(DateTime? date) => date?.ToLocalTime().ToString("dd.MM.yyyy") ?? "—";
    }

    public sealed record LoanStatusOption(string Name, LoanStatus? Value);

    // Рядок журналу філії: які іконки показати, залежить від статусу позики
    public sealed class JournalRow
    {
        public JournalRow(LoanJournalItemDto loan)
        {
            LoanId = loan.LoanId;
            ReaderName = loan.ReaderName;
            BookTitle = loan.BookTitle;
            InventoryNumber = loan.InventoryNumber;
            Status = loan.Status;
            IssueDate = LoansViewModel.FormatDate(loan.IssueDate);
            DueDate = LoansViewModel.FormatDate(loan.DueDate);
            ReturnDate = LoansViewModel.FormatDate(loan.ReturnDate);
            IsOverdue = loan.IsOverdue;
        }

        public int LoanId { get; }

        public string ReaderName { get; }

        public string BookTitle { get; }

        public int InventoryNumber { get; }

        public LoanStatus Status { get; }

        public string StatusText => IsOverdue ? "Прострочено" : LoansViewModel.GetStatusText(Status);

        public string IssueDate { get; }

        public string DueDate { get; }

        public string ReturnDate { get; }

        public bool IsOverdue { get; }

        // Заявка чекає: перевірити наявність примірника і підтвердити видачу
        public bool IsRequested => Status == LoanStatus.Requested;

        // Книга в читача: оформити повернення
        public bool IsIssued => Status == LoanStatus.Issued;

        // Примірник не в читача: можна змінити його статус (списати чи повернути на полицю)
        public bool CanChangeCopyStatus => Status != LoanStatus.Issued;
    }

    // Рядок «Мої позики»
    public sealed class MyLoanRow
    {
        public MyLoanRow(LoanDto loan)
        {
            LoanId = loan.LoanId;
            BookTitle = loan.BookTitle;
            BookAuthor = loan.BookAuthor;
            LibraryName = loan.LibraryName;
            InventoryNumber = loan.InventoryNumber;
            IssueDate = LoansViewModel.FormatDate(loan.IssueDate);
            DueDate = LoansViewModel.FormatDate(loan.DueDate);
            ReturnDate = LoansViewModel.FormatDate(loan.ReturnDate);
            IsOverdue = loan.IsOverdue;
            StatusText = loan.IsOverdue ? "Прострочено" : LoansViewModel.GetStatusText(loan.Status);
        }

        public int LoanId { get; }

        public string BookTitle { get; }

        public string BookAuthor { get; }

        public string LibraryName { get; }

        public int InventoryNumber { get; }

        public string IssueDate { get; }

        public string DueDate { get; }

        public string ReturnDate { get; }

        public bool IsOverdue { get; }

        public string StatusText { get; }
    }
}
