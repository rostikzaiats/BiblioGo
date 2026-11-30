using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Lookups.Dtos;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Domain.Entities;
using BiblioGo.Wpf.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Wpf.Tests.ViewModels
{
    // Unit-тести ViewModel юз кейсу «Переглянути книги, доступні в бібліотеці» (LibraryBooksViewModel):
    // прив'язані властивості, команди LoadCommand / ShowBooksCommand та їх CanExecute
    public class LibraryBooksViewModelTests
    {
        private static readonly LookupItemDto CentralLibrary = new() { Id = 1, Name = "Центральна бібліотека" };

        private readonly Mock<IBookCopyRepository> _bookCopyRepository = new();
        private readonly Mock<ILibraryRepository> _libraryRepository = new();
        private readonly LibraryBooksViewModel _viewModel;

        public LibraryBooksViewModelTests()
        {
            var bookRepository = Mock.Of<IBookRepository>();
            var catalogService = new BookCatalogService(
                bookRepository,
                _bookCopyRepository.Object,
                _libraryRepository.Object,
                NullLogger<BookCatalogService>.Instance);
            var lookupService = new LookupService(
                bookRepository,
                _libraryRepository.Object,
                _bookCopyRepository.Object,
                NullLogger<LookupService>.Instance);

            _viewModel = new LibraryBooksViewModel(catalogService, lookupService);
        }

        [Fact]
        public async Task LoadCommand_LibrariesExist_FillsLibraries()
        {
            // Arrange
            SetupLibraries(new Library { Id = 1, Name = "Центральна бібліотека" }, new Library { Id = 2, Name = "Галицька" });

            // Act
            await _viewModel.LoadCommand.ExecuteAsync(null);

            // Assert
            Assert.Equal(["Центральна бібліотека", "Галицька"], _viewModel.Libraries.Select(library => library.Name));
            Assert.False(_viewModel.HasError);
            Assert.Equal(string.Empty, _viewModel.StatusMessage);
        }

        [Fact]
        public async Task LoadCommand_NoLibraries_ShowsEmptyNetworkMessage()
        {
            // Arrange
            SetupLibraries();

            // Act
            await _viewModel.LoadCommand.ExecuteAsync(null);

            // Assert
            Assert.Empty(_viewModel.Libraries);
            Assert.Equal("У мережі ще немає бібліотек.", _viewModel.StatusMessage);
        }

        [Fact]
        public void ShowBooksCommand_NoLibrarySelected_CannotExecute()
        {
            // Assert
            Assert.False(_viewModel.ShowBooksCommand.CanExecute(null));
        }

        [Fact]
        public void ShowBooksCommand_LibrarySelected_CanExecute()
        {
            // Act
            _viewModel.SelectedLibrary = CentralLibrary;

            // Assert
            Assert.True(_viewModel.ShowBooksCommand.CanExecute(null));
        }

        [Fact]
        public void SelectedLibrary_Changed_NotifiesShowBooksCommand()
        {
            // Arrange
            var canExecuteChanged = false;
            _viewModel.ShowBooksCommand.CanExecuteChanged += (_, _) => canExecuteChanged = true;

            // Act
            _viewModel.SelectedLibrary = CentralLibrary;

            // Assert
            Assert.True(canExecuteChanged);
        }

        [Fact]
        public async Task ShowBooksCommand_BooksAvailable_FillsBooksAndShowsSummary()
        {
            // Arrange
            SetupLibraryExists(true);
            IReadOnlyList<LibraryBookDto> books = [CreateBook(1, "Кобзар", 2), CreateBook(2, "Лісова пісня", 3)];
            SetupAvailableBooks(books);
            _viewModel.SelectedLibrary = CentralLibrary;

            // Act
            await _viewModel.ShowBooksCommand.ExecuteAsync(null);

            // Assert
            Assert.Equal(books, _viewModel.Books);
            Assert.False(_viewModel.HasError);
            Assert.Equal("Книг, які можна взяти: 2, вільних примірників: 5", _viewModel.StatusMessage);
            _bookCopyRepository.Verify(r => r.GetAvailableBooksInLibraryAsync(CentralLibrary.Id, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ShowBooksCommand_NoAvailableBooks_ShowsEmptyLibraryMessage()
        {
            // Arrange
            SetupLibraryExists(true);
            SetupAvailableBooks([]);
            _viewModel.SelectedLibrary = CentralLibrary;

            // Act
            await _viewModel.ShowBooksCommand.ExecuteAsync(null);

            // Assert
            Assert.Empty(_viewModel.Books);
            Assert.Equal("Зараз у цій бібліотеці немає вільних книг.", _viewModel.StatusMessage);
        }

        [Fact]
        public async Task ShowBooksCommand_LibraryNotFound_ShowsServiceErrorAsError()
        {
            // Arrange
            SetupLibraryExists(false);
            _viewModel.SelectedLibrary = CentralLibrary;

            // Act
            await _viewModel.ShowBooksCommand.ExecuteAsync(null);

            // Assert
            Assert.True(_viewModel.HasError);
            Assert.Equal("Бібліотеку не знайдено.", _viewModel.StatusMessage);
            Assert.Empty(_viewModel.Books);
        }

        [Fact]
        public async Task SelectedLibrary_ChangedAfterSearch_ClearsBooksAndStatus()
        {
            // Arrange
            SetupLibraryExists(true);
            SetupAvailableBooks([CreateBook(1, "Кобзар", 1)]);
            _viewModel.SelectedLibrary = CentralLibrary;
            await _viewModel.ShowBooksCommand.ExecuteAsync(null);

            // Act
            _viewModel.SelectedLibrary = new LookupItemDto { Id = 2, Name = "Галицька" };

            // Assert
            Assert.Empty(_viewModel.Books);
            Assert.Equal(string.Empty, _viewModel.StatusMessage);
        }

        [Fact]
        public async Task ShowBooksCommand_BooksLoaded_RaisesPropertyChangedForBinding()
        {
            // Arrange
            SetupLibraryExists(true);
            SetupAvailableBooks([CreateBook(1, "Кобзар", 1)]);
            _viewModel.SelectedLibrary = CentralLibrary;
            var changedProperties = new List<string?>();
            _viewModel.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

            // Act
            await _viewModel.ShowBooksCommand.ExecuteAsync(null);

            // Assert
            Assert.Contains(nameof(LibraryBooksViewModel.Books), changedProperties);
            Assert.Contains(nameof(LibraryBooksViewModel.StatusMessage), changedProperties);
        }

        private void SetupLibraries(params Library[] libraries)
        {
            _libraryRepository
                .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(libraries);
        }

        private void SetupLibraryExists(bool exists)
        {
            _libraryRepository
                .Setup(r => r.ExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(exists);
        }

        private void SetupAvailableBooks(IReadOnlyList<LibraryBookDto> books)
        {
            _bookCopyRepository
                .Setup(r => r.GetAvailableBooksInLibraryAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(books);
        }

        private static LibraryBookDto CreateBook(int id, string title, int availableCopies)
        {
            return new LibraryBookDto { BookId = id, Title = title, Author = "Автор", Genre = "Поезія", Year = 1840, AvailableCopies = availableCopies };
        }
    }
}
