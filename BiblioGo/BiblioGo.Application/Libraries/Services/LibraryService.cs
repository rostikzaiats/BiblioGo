using BiblioGo.Application.Common;
using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Libraries.Commands;
using BiblioGo.Application.Libraries.Dtos;
using BiblioGo.Application.Libraries.Validators;
using BiblioGo.Application.Users.Dtos;
using BiblioGo.Domain.Entities;
using BiblioGo.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace BiblioGo.Application.Libraries.Services
{
    public class LibraryService
    {
        private readonly ILibraryRepository _libraries;
        private readonly IUserRepository _users;
        private readonly ILogger<LibraryService> _logger;

        public LibraryService(
            ILibraryRepository libraries,
            IUserRepository users,
            ILogger<LibraryService> logger)
        {
            _libraries = libraries;
            _users = users;
            _logger = logger;
        }

        // Use case 1: додати нову філію бібліотеки (лише Адміністратор; повертає Id створеної філії)
        public async Task<Result<int>> AddLibraryAsync(AddLibraryCommand command, CancellationToken cancellationToken = default)
        {
            var error = AddLibraryValidator.Validate(command);
            if (error is not null)
            {
                _logger.LogWarning("Adding library rejected: {Reason}", error);
                return Result.Failure<int>(error);
            }

            var actor = await _users.FindByIdAsync(command.ActorId);
            if (actor is null || actor.Role != UserRole.Administrator)
            {
                _logger.LogWarning("Adding library rejected: actor {ActorId} not found or not admin", command.ActorId);
                return Result.Failure<int>("Ви не маєте прав для додавання філії");
            }

            var name = command.Name.Trim();

            if (await _libraries.ExistsByNameAsync(name, cancellationToken))
            {
                _logger.LogWarning("Adding library rejected: library {Name} already exists", name);
                return Result.Failure<int>("Філія з такою назвою вже є в мережі");
            }

            var libraryId = await _libraries.AddAsync(
                new Library
                {
                    Name = name,
                    Address = command.Address.Trim(),
                    ContactInfo = command.ContactInfo.Trim()
                },
                cancellationToken);

            _logger.LogInformation("Library {LibraryId} added by administrator {ActorId}", libraryId, command.ActorId);
            return Result.Success(libraryId);
        }
        // Адміністрування use case 2: Редагувати інформацію про філію
        public async Task<Result>UpdateLibraryAsync(UpdateLibraryCommand command, CancellationToken cancellationToken = default)
        {
            var error = UpdateLibraryValidator.Validate(command);
            if (error is not null)
            {
                _logger.LogWarning("Updating library rejected: {Reason}", error);
                return Result.Failure(error);
            }
            var actor = await _users.FindByIdAsync(command.ActorId);
            if (actor is null || actor.Role != UserRole.Administrator)
            {
                _logger.LogWarning("Updating Library rejected: actor {ActorId} not found or not admin", command.ActorId);
                return Result.Failure("Ви не маєте прав для редагування філію");
            }

            var library = await _libraries.GetByIdAsync(command.LibraryId, cancellationToken);
            if (library is null)
            {
                _logger.LogWarning("Updating library rejected: {LibraryId} library not found", command.LibraryId);
                return Result.Failure("Філію не знайдено");
            }

            library.ContactInfo = command.ContactInfo.Trim();
            library.Address = command.Address.Trim();
            await _libraries.UpdateAsync(library, cancellationToken);
            _logger.LogInformation("Library updated: {LibraryId}", command.LibraryId);
            return Result.Success();
        }

        // Адміністрування use case 3: Видалити / деактивувати філію.
        // Філія не стирається з бази (на неї посилаються примірники та бібліотекарі),
        // а позначається неактивною і зникає з усіх списків філій
        public async Task<Result> DeactivateLibraryAsync(DeactivateLibraryCommand command, CancellationToken cancellationToken = default)
        {
            var error = DeactivateLibraryValidator.Validate(command);
            if (error is not null)
            {
                _logger.LogWarning("Deactivating library rejected: {Reason}", error);
                return Result.Failure(error);
            }

            var actor = await _users.FindByIdAsync(command.ActorId);
            if (actor is null || actor.Role != UserRole.Administrator)
            {
                _logger.LogWarning("Deactivating library rejected: actor {ActorId} not found or not admin", command.ActorId);
                return Result.Failure("Ви не маєте прав для деактивації філії");
            }

            var library = await _libraries.GetByIdAsync(command.LibraryId, cancellationToken);
            if (library is null)
            {
                _logger.LogWarning("Deactivating library rejected: {LibraryId} library not found", command.LibraryId);
                return Result.Failure("Філію не знайдено");
            }

            if (!library.IsActive)
            {
                _logger.LogWarning("Deactivating library rejected: {LibraryId} already inactive", command.LibraryId);
                return Result.Failure("Філія вже деактивована");
            }

            library.IsActive = false;
            await _libraries.UpdateAsync(library, cancellationToken);
            _logger.LogInformation("Library {LibraryId} deactivated by administrator {ActorId}", command.LibraryId, command.ActorId);
            return Result.Success();
        }

        // Адміністрування use case 5: Прив'язати бібліотекаря до філії.
        // Бібліотекар отримує доступ до фонду вибраної філії; повторна прив'язка переносить його в іншу філію
        public async Task<Result> AssignLibrarianAsync(AssignLibrarianCommand command, CancellationToken cancellationToken = default)
        {
            var error = AssignLibrarianValidator.Validate(command);
            if (error is not null)
            {
                _logger.LogWarning("Assigning librarian rejected: {Reason}", error);
                return Result.Failure(error);
            }

            var actor = await _users.FindByIdAsync(command.ActorId);
            if (actor is null || actor.Role != UserRole.Administrator)
            {
                _logger.LogWarning("Assigning librarian rejected: actor {ActorId} not found or not admin", command.ActorId);
                return Result.Failure("Ви не маєте прав для прив'язки бібліотекаря до філії");
            }

            var librarian = await _users.FindByIdAsync(command.LibrarianId);
            if (librarian is null)
            {
                _logger.LogWarning("Assigning librarian rejected: user {LibrarianId} not found", command.LibrarianId);
                return Result.Failure("Користувача не знайдено");
            }

            if (librarian.Role != UserRole.Librarian)
            {
                _logger.LogWarning("Assigning librarian rejected: user {LibrarianId} is not a librarian", command.LibrarianId);
                return Result.Failure("До філії можна прив'язати лише користувача з роллю «Бібліотекар»");
            }

            var library = await _libraries.GetByIdAsync(command.LibraryId, cancellationToken);
            if (library is null)
            {
                _logger.LogWarning("Assigning librarian rejected: library {LibraryId} not found", command.LibraryId);
                return Result.Failure("Філію не знайдено");
            }

            if (!library.IsActive)
            {
                _logger.LogWarning("Assigning librarian rejected: library {LibraryId} is inactive", command.LibraryId);
                return Result.Failure("Філію деактивовано, до неї не можна прив'язати бібліотекаря");
            }

            if (librarian.LibraryId == command.LibraryId)
            {
                _logger.LogWarning("Assigning librarian rejected: {LibrarianId} already assigned to {LibraryId}", command.LibrarianId, command.LibraryId);
                return Result.Failure("Бібліотекар уже прив'язаний до цієї філії");
            }

            librarian.LibraryId = command.LibraryId;
            await _users.UpdateAsync(librarian);
            _logger.LogInformation("Librarian {LibrarianId} assigned to library {LibraryId} by administrator {ActorId}",
                command.LibrarianId, command.LibraryId, command.ActorId);
            return Result.Success();
        }

        public async Task<Result<IReadOnlyList<LibrarianDto>>> GetLibrariansAsync(CancellationToken cancellationToken = default)
        {
            var librarians = await _users.GetByRoleAsync(UserRole.Librarian, cancellationToken);
            IReadOnlyList<LibrarianDto> items = librarians
                .Select(user => new LibrarianDto
                {
                    Id = user.Id,
                    FullName = $"{user.LastName} {user.FirstName}".Trim(),
                    Email = user.Email,
                    LibraryId = user.LibraryId,
                    LibraryName = user.Library?.Name ?? string.Empty
                })
                .ToList();

            _logger.LogInformation("Loaded {Count} librarians", items.Count);
            return Result.Success(items);
        }

        public async Task<Result<IReadOnlyList<LibraryDto>>> GetLibrariesAsync(CancellationToken cancellationToken = default)
        {
            var libraries = await _libraries.GetAllAsync(cancellationToken);
            IReadOnlyList<LibraryDto> items = libraries
                .Select(library => new LibraryDto { Id = library.Id, Name = library.Name, Address = library.Address,
                    ContactInfo = library.ContactInfo})
                .ToList();

            _logger.LogInformation("Loaded {Count} libraries for dropdown", items.Count);
            return Result.Success(items);
        }
    }
}
