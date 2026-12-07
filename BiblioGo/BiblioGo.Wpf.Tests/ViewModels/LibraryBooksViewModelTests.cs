using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Lookups.Dtos;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Domain.Entities;
using BiblioGo.Wpf.Navigation;
using BiblioGo.Wpf.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Wpf.Tests.ViewModels
{
    // Unit-тести ViewModel юз кейсу «Переглянути книги, доступні в бібліотеці» (LibraryBooksViewModel):
    // прив'язані властивості, автозавантаження після вибору бібліотеки, команди та їх CanExecute
    public class LibraryBooksViewModelTests
    {
        private static readonly LookupItemDto CentralLibrary = new() { Id = 1, Name = "Центральна бібліотека" };
        private static readonly LookupItemDto GalytskaLibrary = new() { Id = 2, Name = "Галицька" };

        private readonly Mock<IBookCopyRepository> _bookCopyRepository = new();
        private readonly Mock<ILibraryRepository> _libraryRepository = new();
        private readonly Mock<IBookDetailsNavigator> _navigator = new();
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

            _libraryRepository
                .Setup(r => r.ExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _viewModel = new LibraryBooksViewModel(catalogService, lookupService, _navigator.Object);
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
        public void EmptyListText_BeforeLibrarySelected_TellsWhatToDo()
        {
            // Assert
            Assert.Equal("Оберіть бібліотеку, і тут з'являться книги, які там можна взяти зараз", _viewModel.EmptyListText);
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
            // Arrange
            SetupAvailableBooks([]);

            // Act
            _viewModel.SelectedLibrary = CentralLibrary;

            // Assert
            Assert.True(_viewModel.ShowBooksCommand.CanExecute(null));
        }

        [Fact]
        public void SelectedLibrary_Changed_NotifiesShowBooksCommand()
        {
            // Arrange
            SetupAvailableBooks([]);
            var canExecuteChanged = false;
            _viewModel.ShowBooksCommand.CanExecuteChanged += (_, _) => canExecuteChanged = true;

            // Act
            _viewModel.SelectedLibrary = CentralLibrary;

            // Assert
            Assert.True(canExecuteChanged);
        }

        [Fact]
        public void SelectedLibrary_Selected_LoadsBooksAndShowsSummaryWithoutButton()
        {
            // Arrange
            IReadOnlyList<LibraryBookDto> books = [CreateBook(1, "Кобзар", 2), CreateBook(2, "Лісова пісня", 3)];
            SetupAvailableBooks(books);

            // Act
            _viewModel.SelectedLibrary = CentralLibrary;

            // Assert
            Assert.Equal(books, _viewModel.Books);
            Assert.False(_viewModel.HasError);
            Assert.Equal("Книг, які можна взяти: 2, вільних примірників: 5", _viewModel.StatusMessage);
            _bookCopyRepository.Verify(r => r.GetAvailableBooksInLibraryAsync(CentralLibrary.Id, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ShowBooksCommand_Executed_ReloadsBooksOfSelectedLibrary()
        {
            // Arrange
            SetupAvailableBooks([CreateBook(1, "Кобзар", 1)]);
            _viewModel.SelectedLibrary = CentralLibrary;

            // Act
            await _viewModel.ShowBooksCommand.ExecuteAsync(null);

            // Assert
            _bookCopyRepository.Verify(r => r.GetAvailableBooksInLibraryAsync(CentralLibrary.Id, It.IsAny<CancellationToken>()), Times.Exactly(2));
            Assert.Single(_viewModel.Books);
        }

        [Fact]
        public void SelectedLibrary_NoAvailableBooks_ShowsMessageInEmptyTable()
        {
            // Arrange
            SetupAvailableBooks([]);

            // Act
            _viewModel.SelectedLibrary = CentralLibrary;

            // Assert
            Assert.Empty(_viewModel.Books);
            Assert.Equal("Зараз у цій бібліотеці немає вільних книг", _viewModel.EmptyListText);
            Assert.Equal(string.Empty, _viewModel.StatusMessage);
        }

        [Fact]
        public void SelectedLibrary_LibraryNotFound_ShowsServiceErrorAsError()
        {
            // Arrange
            _libraryRepository
                .Setup(r => r.ExistsAsync(CentralLibrary.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act
            _viewModel.SelectedLibrary = CentralLibrary;

            // Assert
            Assert.True(_viewModel.HasError);
            Assert.Equal("Бібліотеку не знайдено.", _viewModel.StatusMessage);
            Assert.Empty(_viewModel.Books);
        }

        [Fact]
        public void SelectedLibrary_ChangedToAnother_ShowsBooksOfNewLibrary()
        {
            // Arrange
            SetupBooksFor(CentralLibrary.Id, [CreateBook(1, "Кобзар", 1)]);
            SetupBooksFor(GalytskaLibrary.Id, [CreateBook(2, "Лісова пісня", 1), CreateBook(3, "Собор", 2)]);
            _viewModel.SelectedLibrary = CentralLibrary;

            // Act
            _viewModel.SelectedLibrary = GalytskaLibrary;

            // Assert
            Assert.Equal(["Лісова пісня", "Собор"], _viewModel.Books.Select(book => book.Title));
        }

        [Fact]
        public void SelectedLibrary_ChangedWhileLoading_IgnoresLateResponseOfPreviousLibrary()
        {
            // Arrange: книги Центральної «довго вантажаться», а Галицької — одразу
            var slowCentralBooks = new TaskCompletionSource<IReadOnlyList<LibraryBookDto>>();
            _bookCopyRepository
                .Setup(r => r.GetAvailableBooksInLibraryAsync(CentralLibrary.Id, It.IsAny<CancellationToken>()))
                .Returns(slowCentralBooks.Task);
            SetupBooksFor(GalytskaLibrary.Id, [CreateBook(2, "Лісова пісня", 1)]);
            _viewModel.SelectedLibrary = CentralLibrary;
            _viewModel.SelectedLibrary = GalytskaLibrary;

            // Act: відповідь для Центральної приходить уже після вибору Галицької
            slowCentralBooks.SetResult([CreateBook(1, "Кобзар", 1)]);

            // Assert
            Assert.Equal(["Лісова пісня"], _viewModel.Books.Select(book => book.Title));
        }

        [Fact]
        public void OpenBookDetailsCommand_BookActivated_OpensDetailsOfThatBook()
        {
            // Act
            _viewModel.OpenBookDetailsCommand.Execute(CreateBook(7, "Кобзар", 1));

            // Assert
            _navigator.Verify(n => n.ShowBookDetails(7), Times.Once);
        }

        [Fact]
        public void OpenBookDetailsCommand_NoBook_DoesNothing()
        {
            // Act
            _viewModel.OpenBookDetailsCommand.Execute(null);

            // Assert
            _navigator.Verify(n => n.ShowBookDetails(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void SelectedLibrary_BooksLoaded_RaisesPropertyChangedForBinding()
        {
            // Arrange
            SetupAvailableBooks([CreateBook(1, "Кобзар", 1)]);
            var changedProperties = new List<string?>();
            _viewModel.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

            // Act
            _viewModel.SelectedLibrary = CentralLibrary;

            // Assert
            Assert.Contains(nameof(LibraryBooksViewModel.Books), changedProperties);
            Assert.Contains(nameof(LibraryBooksViewModel.StatusMessage), changedProperties);
            Assert.Contains(nameof(LibraryBooksViewModel.EmptyListText), changedProperties);
        }

        private void SetupLibraries(params Library[] libraries)
        {
            _libraryRepository
                .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(libraries);
        }

        private void SetupAvailableBooks(IReadOnlyList<LibraryBookDto> books)
        {
            _bookCopyRepository
                .Setup(r => r.GetAvailableBooksInLibraryAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(books);
        }

        private void SetupBooksFor(int libraryId, IReadOnlyList<LibraryBookDto> books)
        {
            _bookCopyRepository
                .Setup(r => r.GetAvailableBooksInLibraryAsync(libraryId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(books);
        }

        private static LibraryBookDto CreateBook(int id, string title, int availableCopies)
        {
            return new LibraryBookDto { BookId = id, Title = title, Author = "Автор", Genre = "Поезія", Year = 1840, AvailableCopies = availableCopies };
        }
    }
}
