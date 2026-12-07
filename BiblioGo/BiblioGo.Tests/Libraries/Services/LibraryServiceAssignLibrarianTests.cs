using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Libraries.Commands;
using BiblioGo.Application.Libraries.Services;
using BiblioGo.Domain.Entities;
using BiblioGo.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Tests.Libraries.Services
{
    // Unit-тести юз кейсу «Прив'язати бібліотекаря до філії» (LibraryService.AssignLibrarianAsync, GetLibrariansAsync)
    public class LibraryServiceAssignLibrarianTests
    {
        private const int AdminId = 1;
        private const int LibrarianId = 7;
        private const int LibraryId = 12;
        private const int OtherLibraryId = 15;

        private readonly Mock<ILibraryRepository> _libraryRepository = new();
        private readonly Mock<IUserRepository> _userRepository = new();
        private readonly LibraryService _service;

        public LibraryServiceAssignLibrarianTests()
        {
            _service = new LibraryService(
                _libraryRepository.Object,
                _userRepository.Object,
                NullLogger<LibraryService>.Instance);
        }

        [Fact]
        public async Task AssignLibrarianAsync_NotAssignedLibrarian_ReturnsSuccess()
        {
            // Arrange
            SetupAdminLibrarianAndLibrary(currentLibraryId: null);

            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public async Task AssignLibrarianAsync_NotAssignedLibrarian_SavesLibraryIdAndKeepsOtherData()
        {
            // Arrange
            SetupAdminLibrarianAndLibrary(currentLibraryId: null);

            // Act
            await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            _userRepository.Verify(
                r => r.UpdateAsync(It.Is<User>(user => user.Id == LibrarianId
                    && user.LibraryId == LibraryId
                    && user.Role == UserRole.Librarian
                    && user.Email == "librarian@mail.com")),
                Times.Once);
        }

        [Fact]
        public async Task AssignLibrarianAsync_LibrarianInOtherLibrary_MovesToNewLibrary()
        {
            // Arrange
            SetupAdminLibrarianAndLibrary(currentLibraryId: OtherLibraryId);

            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            Assert.True(result.IsSuccess);
            _userRepository.Verify(
                r => r.UpdateAsync(It.Is<User>(user => user.Id == LibrarianId && user.LibraryId == LibraryId)),
                Times.Once);
        }

        [Fact]
        public async Task AssignLibrarianAsync_AlreadyInThisLibrary_ReturnsFailureAndDoesNotSave()
        {
            // Arrange
            SetupAdminLibrarianAndLibrary(currentLibraryId: LibraryId);

            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            VerifyNothingSaved();
        }

        [Theory]
        [InlineData(UserRole.Reader)]
        [InlineData(UserRole.Administrator)]
        public async Task AssignLibrarianAsync_TargetIsNotLibrarian_ReturnsFailureAndDoesNotSave(UserRole targetRole)
        {
            // Arrange
            SetupAdmin();
            _userRepository
                .Setup(r => r.FindByIdAsync(LibrarianId))
                .ReturnsAsync(new User { Id = LibrarianId, Role = targetRole });
            SetupLibraryExists(true);

            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            VerifyNothingSaved();
        }

        [Fact]
        public async Task AssignLibrarianAsync_LibrarianNotFound_ReturnsFailureAndDoesNotSave()
        {
            // Arrange
            SetupAdmin();
            _userRepository.Setup(r => r.FindByIdAsync(LibrarianId)).ReturnsAsync((User?)null);
            SetupLibraryExists(true);

            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            VerifyNothingSaved();
        }

        [Fact]
        public async Task AssignLibrarianAsync_LibraryNotFound_ReturnsFailureAndDoesNotSave()
        {
            // Arrange
            SetupAdminLibrarianAndLibrary(currentLibraryId: null);
            SetupLibraryExists(false);

            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            VerifyNothingSaved();
        }

        [Fact]
        public async Task AssignLibrarianAsync_LibraryIsInactive_ReturnsFailureAndDoesNotSave()
        {
            // Arrange
            SetupAdminLibrarianAndLibrary(currentLibraryId: null);
            SetupLibraryExists(exists: true, isActive: false);

            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            VerifyNothingSaved();
        }

        [Theory]
        [InlineData(UserRole.Reader)]
        [InlineData(UserRole.Librarian)]
        public async Task AssignLibrarianAsync_ActorIsNotAdministrator_ReturnsFailureAndDoesNotSave(UserRole actorRole)
        {
            // Arrange
            _userRepository
                .Setup(r => r.FindByIdAsync(AdminId))
                .ReturnsAsync(new User { Id = AdminId, Role = actorRole });

            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            _userRepository.Verify(r => r.FindByIdAsync(LibrarianId), Times.Never);
            VerifyNothingSaved();
        }

        [Fact]
        public async Task AssignLibrarianAsync_ActorNotFound_ReturnsFailureAndDoesNotSave()
        {
            // Arrange
            _userRepository.Setup(r => r.FindByIdAsync(AdminId)).ReturnsAsync((User?)null);

            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            VerifyNothingSaved();
        }

        [Theory]
        [InlineData(0, LibrarianId, LibraryId)]
        [InlineData(-5, LibrarianId, LibraryId)]
        [InlineData(AdminId, 0, LibraryId)]
        [InlineData(AdminId, -2, LibraryId)]
        [InlineData(AdminId, LibrarianId, 0)]
        [InlineData(AdminId, LibrarianId, -3)]
        public async Task AssignLibrarianAsync_InvalidIds_ReturnsFailureAndSkipsRepositories(int actorId, int librarianId, int libraryId)
        {
            // Act
            var result = await _service.AssignLibrarianAsync(CreateCommand(actorId, librarianId, libraryId));

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            _userRepository.Verify(r => r.FindByIdAsync(It.IsAny<int>()), Times.Never);
            _libraryRepository.Verify(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
            VerifyNothingSaved();
        }

        [Fact]
        public async Task GetLibrariansAsync_LibrariansExist_MapsNamesAndLibraries()
        {
            // Arrange
            IReadOnlyList<User> stored = new List<User>
            {
                new() { Id = 7, FirstName = "Олена", LastName = "Коваль", Email = "o@mail.com", Role = UserRole.Librarian,
                        LibraryId = LibraryId, Library = new Library { Id = LibraryId, Name = "Центральна" } },
                new() { Id = 8, FirstName = "Іван", LastName = "Мельник", Email = "i@mail.com", Role = UserRole.Librarian }
            };
            _userRepository
                .Setup(r => r.GetByRoleAsync(UserRole.Librarian, It.IsAny<CancellationToken>()))
                .ReturnsAsync(stored);

            // Act
            var result = await _service.GetLibrariansAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Value.Count);
            Assert.Equal("Коваль Олена", result.Value[0].FullName);
            Assert.Equal(LibraryId, result.Value[0].LibraryId);
            Assert.Equal("Центральна", result.Value[0].LibraryName);
            Assert.Null(result.Value[1].LibraryId);
            Assert.Equal(string.Empty, result.Value[1].LibraryName);
        }

        [Fact]
        public async Task GetLibrariansAsync_NoLibrarians_ReturnsSuccessWithEmptyList()
        {
            // Arrange
            _userRepository
                .Setup(r => r.GetByRoleAsync(UserRole.Librarian, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<User>());

            // Act
            var result = await _service.GetLibrariansAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(result.Value);
        }

        private static AssignLibrarianCommand CreateCommand(
            int actorId = AdminId,
            int librarianId = LibrarianId,
            int libraryId = LibraryId) => new()
        {
            ActorId = actorId,
            LibrarianId = librarianId,
            LibraryId = libraryId
        };

        private void SetupAdmin()
        {
            _userRepository
                .Setup(r => r.FindByIdAsync(AdminId))
                .ReturnsAsync(new User { Id = AdminId, Email = "admin@mail.com", Role = UserRole.Administrator });
        }

        private void SetupLibraryExists(bool exists, bool isActive = true)
        {
            _libraryRepository
                .Setup(r => r.GetByIdAsync(LibraryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(exists
                    ? new Library { Id = LibraryId, Name = "Центральна", Address = "вул. Шевченка, 1", IsActive = isActive }
                    : null);
        }

        private void SetupAdminLibrarianAndLibrary(int? currentLibraryId)
        {
            SetupAdmin();
            _userRepository
                .Setup(r => r.FindByIdAsync(LibrarianId))
                .ReturnsAsync(new User
                {
                    Id = LibrarianId,
                    Email = "librarian@mail.com",
                    Role = UserRole.Librarian,
                    LibraryId = currentLibraryId
                });
            _userRepository.Setup(r => r.UpdateAsync(It.IsAny<User>())).Returns(Task.CompletedTask);
            SetupLibraryExists(true);
        }

        private void VerifyNothingSaved()
        {
            _userRepository.Verify(r => r.UpdateAsync(It.IsAny<User>()), Times.Never);
        }
    }
}
