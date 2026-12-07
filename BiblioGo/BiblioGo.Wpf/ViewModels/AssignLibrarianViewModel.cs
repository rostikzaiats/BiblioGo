using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Libraries.Commands;
using BiblioGo.Application.Libraries.Dtos;
using BiblioGo.Application.Libraries.Services;
using BiblioGo.Application.Users.Dtos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel вікна «Прив'язати бібліотекаря до філії» (Адміністрування, use case 5).
    // Вікно лише прив'язується (Binding) до властивостей і команд цього класу
    public partial class AssignLibrarianViewModel : ObservableObject
    {
        private readonly LibraryService _libraryService;
        private readonly ICurrentUserSession _session;

        public AssignLibrarianViewModel(LibraryService libraryService, ICurrentUserSession session)
        {
            _libraryService = libraryService;
            _session = session;
        }

        // Бібліотекарі для першої випадайки
        [ObservableProperty]
        private IReadOnlyList<LibrarianDto> _librarians = Array.Empty<LibrarianDto>();

        // Філії для другої випадайки
        [ObservableProperty]
        private IReadOnlyList<LibraryDto> _libraries = Array.Empty<LibraryDto>();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CurrentLibraryText))]
        [NotifyCanExecuteChangedFor(nameof(AssignCommand))]
        private LibrarianDto? _selectedLibrarian;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(AssignCommand))]
        private LibraryDto? _selectedLibrary;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        // true — повідомлення про успіх (зелене), false — звичайне або помилка
        [ObservableProperty]
        private bool _isSuccess;

        // Будь-яке нове повідомлення спочатку вважається не успіхом
        partial void OnStatusMessageChanging(string value) => IsSuccess = false;

        // Поточна філія вибраного бібліотекаря
        public string CurrentLibraryText
        {
            get
            {
                if (SelectedLibrarian is null)
                {
                    return "Оберіть бібліотекаря";
                }

                return string.IsNullOrEmpty(SelectedLibrarian.LibraryName)
                    ? "Зараз: не прив'язаний до жодної філії"
                    : $"Зараз: {SelectedLibrarian.LibraryName}";
            }
        }

        // Після вибору бібліотекаря у другій випадайці одразу показується його поточна філія
        partial void OnSelectedLibrarianChanged(LibrarianDto? value)
        {
            SelectedLibrary = value?.LibraryId is int libraryId
                ? Libraries.FirstOrDefault(library => library.Id == libraryId)
                : null;
            StatusMessage = string.Empty;
        }

        [RelayCommand]
        private async Task LoadAsync()
        {
            var librariesResult = await _libraryService.GetLibrariesAsync();
            if (librariesResult.IsFailure)
            {
                StatusMessage = librariesResult.Error;
                return;
            }

            var librariansResult = await _libraryService.GetLibrariansAsync();
            if (librariansResult.IsFailure)
            {
                StatusMessage = librariansResult.Error;
                return;
            }

            Libraries = librariesResult.Value;
            Librarians = librariansResult.Value;

            if (Librarians.Count == 0)
            {
                StatusMessage = "Немає користувачів з роллю «Бібліотекар». Спочатку змініть роль користувача.";
            }
        }

        // Кнопка активна, коли вибрано і бібліотекаря, і філію, відмінну від його поточної
        private bool CanAssign()
        {
            return SelectedLibrarian is not null
                && SelectedLibrary is not null
                && SelectedLibrary.Id != SelectedLibrarian.LibraryId;
        }

        [RelayCommand(CanExecute = nameof(CanAssign))]
        private async Task AssignAsync()
        {
            var user = _session.User;
            if (user is null)
            {
                StatusMessage = "Спочатку увійдіть.";
                return;
            }

            var librarian = SelectedLibrarian;
            var library = SelectedLibrary;
            if (librarian is null || library is null)
            {
                StatusMessage = "Оберіть бібліотекаря і філію.";
                return;
            }

            var command = new AssignLibrarianCommand
            {
                ActorId = user.UserId,
                LibrarianId = librarian.Id,
                LibraryId = library.Id
            };

            var result = await _libraryService.AssignLibrarianAsync(command);
            if (result.IsFailure)
            {
                StatusMessage = result.Error;
                return;
            }

            // Перезавантажуємо список, щоб у бібліотекаря оновилась поточна філія
            await LoadAsync();
            SelectedLibrarian = Librarians.FirstOrDefault(item => item.Id == librarian.Id);
            StatusMessage = $"Готово! {librarian.FullName} прив'язаний до філії «{library.Name}»";
            IsSuccess = true;
        }
    }
}
