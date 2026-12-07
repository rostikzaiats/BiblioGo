using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Libraries.Commands;
using BiblioGo.Application.Libraries.Services;
using BiblioGo.Domain.Entities;
using BiblioGo.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Tests.Libraries.Services
{
    // Unit-тести юз кейсу «Видалити / деактивувати філію» (LibraryService.DeactivateLibraryAsync)
    public class LibraryServiceDeactivateLibraryTests
    {
        private const int AdminId = 1;
        private const int LibraryId = 12;
        private const string StoredName = "Центральна бібліотека";
        private const string StoredAddress = "м. Львів, вул. Стрийська, 10";
        private const string StoredContactInfo = "+380321234567, central@bibliogo.com";

        private readonly Mock<ILibraryRepository> _libraryRepository = new();
        private readonly Mock<IUserRepository> _userRepository = new();
        private readonly LibraryService _service;

        public LibraryServiceDeactivateLibraryTests()
        {
            _service = new LibraryService(
                _libraryRepository.Object,
                _userRepository.Object,
                NullLogger<LibraryService>.Instance);
        }

        [Fact]
        public async Task DeactivateLibraryAsync_ActiveLibrary_ReturnsSuccess()
        {
            // Arrange
            SetupAdminAndLibrary(isActive: true);

            // Act
            var result = await _service.DeactivateLibraryAsync(CreateCommand());

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Fact]
        public async Task DeactivateLibraryAsync_ActiveLibrary_SavesInactiveAndKeepsOtherData()
        {
            // Arrange
            SetupAdminAndLibrary(isActive: true);

            // Act
            await _service.DeactivateLibraryAsync(CreateCommand());

            // Assert
            _libraryRepository.Verify(
                r => r.UpdateAsync(
                    It.Is<Library>(library => library.Id == LibraryId
                        && !library.IsActive
                        && library.Name == StoredName
                        && library.Address == StoredAddress
                        && library.ContactInfo == StoredContactInfo),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task DeactivateLibraryAsync_LibraryAlreadyInactive_ReturnsFailureAndDoesNotSave()
        {
            // Arrange
            SetupAdminAndLibrary(isActive: false);

            // Act
            var result = await _service.DeactivateLibraryAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            _libraryRepository.Verify(r => r.UpdateAsync(It.IsAny<Library>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Theory]
        [InlineData(UserRole.Reader)]
        [InlineData(UserRole.Librarian)]
        public async Task DeactivateLibraryAsync_ActorIsNotAdministrator_ReturnsFailureAndDoesNotSave(UserRole actorRole)
        {
            // Arrange
            _userRepository
                .Setup(r => r.FindByIdAsync(AdminId))
                .ReturnsAsync(new User { Id = AdminId, Role = actorRole });

            // Act
            var result = await _service.DeactivateLibraryAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            VerifyLibraryNotTouched();
        }

        [Fact]
        public async Task DeactivateLibraryAsync_ActorNotFound_ReturnsFailureAndDoesNotSave()
        {
            // Arrange
            _userRepository.Setup(r => r.FindByIdAsync(AdminId)).ReturnsAsync((User?)null);

            // Act
            var result = await _service.DeactivateLibraryAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            VerifyLibraryNotTouched();
        }

        [Fact]
        public async Task DeactivateLibraryAsync_LibraryNotFound_ReturnsFailureAndDoesNotSave()
        {
            // Arrange
            SetupAdmin();
            _libraryRepository
                .Setup(r => r.GetByIdAsync(LibraryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Library?)null);

            // Act
            var result = await _service.DeactivateLibraryAsync(CreateCommand());

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            _libraryRepository.Verify(r => r.UpdateAsync(It.IsAny<Library>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Theory]
        [InlineData(0, LibraryId)]
        [InlineData(-5, LibraryId)]
        [InlineData(AdminId, 0)]
        [InlineData(AdminId, -3)]
        public async Task DeactivateLibraryAsync_InvalidIds_ReturnsFailureAndSkipsRepositories(int actorId, int libraryId)
        {
            // Act
            var result = await _service.DeactivateLibraryAsync(CreateCommand(actorId, libraryId));

            // Assert
            Assert.True(result.IsFailure);
            Assert.False(string.IsNullOrWhiteSpace(result.Error));
            _userRepository.Verify(r => r.FindByIdAsync(It.IsAny<int>()), Times.Never);
            VerifyLibraryNotTouched();
        }

        private static DeactivateLibraryCommand CreateCommand(int actorId = AdminId, int libraryId = LibraryId) => new()
        {
            ActorId = actorId,
            LibraryId = libraryId
        };

        private void SetupAdmin()
        {
            _userRepository
                .Setup(r => r.FindByIdAsync(AdminId))
                .ReturnsAsync(new User { Id = AdminId, Email = "admin@mail.com", Role = UserRole.Administrator });
        }

        private void SetupAdminAndLibrary(bool isActive)
        {
            SetupAdmin();
            _libraryRepository
                .Setup(r => r.GetByIdAsync(LibraryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Library
                {
                    Id = LibraryId,
                    Name = StoredName,
                    Address = StoredAddress,
                    ContactInfo = StoredContactInfo,
                    IsActive = isActive
                });
            _libraryRepository
                .Setup(r => r.UpdateAsync(It.IsAny<Library>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        }

        private void VerifyLibraryNotTouched()
        {
            _libraryRepository.Verify(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
            _libraryRepository.Verify(r => r.UpdateAsync(It.IsAny<Library>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
