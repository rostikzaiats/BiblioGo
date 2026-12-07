using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Libraries.Commands;
using BiblioGo.Application.Libraries.Dtos;
using BiblioGo.Application.Libraries.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BiblioGo.Wpf.ViewModels
{
    // ViewModel вікна «Видалити / деактивувати філію» (Адміністрування, use case 3).
    // Вікно лише прив'язується (Binding) до властивостей і команд цього класу
    public partial class DeactivateLibraryViewModel : ObservableObject
    {
        private readonly LibraryService _libraryService;
        private readonly ICurrentUserSession _session;

        public DeactivateLibraryViewModel(LibraryService libraryService, ICurrentUserSession session)
        {
            _libraryService = libraryService;
            _session = session;
        }

        // Активні філії для випадайки
        [ObservableProperty]
        private IReadOnlyList<LibraryDto> _libraries = Array.Empty<LibraryDto>();

        // Вибрана філія: від неї залежать картка з даними і доступність кнопки
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSelection))]
        [NotifyCanExecuteChangedFor(nameof(DeactivateCommand))]
        private LibraryDto? _selectedLibrary;

        // Галочка «Я підтверджую»: без неї деактивувати не можна
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeactivateCommand))]
        private bool _isConfirmed;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _isSuccess;

        public bool HasSelection => SelectedLibrary is not null;

        partial void OnSelectedLibraryChanged(LibraryDto? value)
        {
            IsConfirmed = false;
            if (value is not null)
            {
                StatusMessage = string.Empty;
            }
        }

        [RelayCommand]
        private async Task LoadAsync()
        {
            var result = await _libraryService.GetLibrariesAsync();
            if (result.IsFailure)
            {
                ShowError(result.Error);
                return;
            }

            Libraries = result.Value;
        }

        private bool CanDeactivate() => SelectedLibrary is not null && IsConfirmed;

        [RelayCommand(CanExecute = nameof(CanDeactivate))]
        private async Task DeactivateAsync()
        {
            var user = _session.User;
            if (user is null)
            {
                ShowError("Спочатку увійдіть.");
                return;
            }

            var library = SelectedLibrary;
            if (library is null)
            {
                ShowError("Оберіть філію.");
                return;
            }

            var command = new DeactivateLibraryCommand
            {
                ActorId = user.UserId,
                LibraryId = library.Id
            };

            var result = await _libraryService.DeactivateLibraryAsync(command);
            if (result.IsFailure)
            {
                ShowError(result.Error);
                return;
            }

            // Деактивована філія зникає зі списку
            await LoadAsync();
            SelectedLibrary = null;
            IsSuccess = true;
            StatusMessage = $"Готово! Філію «{library.Name}» деактивовано";
        }

        private void ShowError(string message)
        {
            IsSuccess = false;
            StatusMessage = message;
        }
    }
}
