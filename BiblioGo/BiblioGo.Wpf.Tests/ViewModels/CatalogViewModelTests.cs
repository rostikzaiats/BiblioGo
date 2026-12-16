using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Users.Dtos;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Domain.Entities;
using BiblioGo.Domain.Enums;
using BiblioGo.Wpf.Services;
using BiblioGo.Wpf.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Wpf.Tests.ViewModels
{
    // Unit-тести ViewModel вкладки «Усі книги» (CatalogViewModel): пошук і фільтри, сортування по колонці,
    // дії над книгою за роллю (відкриття вікон через IDialogService, видалення з підтвердженням)
    public class CatalogViewModelTests
    {
        private static readonly CatalogBookDto Kobzar = new()
        {
            Id = 7, Title = "Кобзар", Author = "Тарас Шевченко", Genre = "Поезія", Year = 1840, Libraries = "Центральна"
        };

        private readonly Mock<IBookRepository> _bookRepository = new();
        private readonly Mock<IBookCopyRepository> _bookCopyRepository = new();
        private readonly Mock<ILibraryRepository> _libraryRepository = new();
        private readonly Mock<IDialogService> _dialogs = new();

        public CatalogViewModelTests()
        {
            _bookRepository.Setup(r => r.GetGenresAsync(It.IsAny<CancellationToken>())).ReturnsAsync(["Поезія", "Роман"]);
            _libraryRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Library { Id = 1, Name = "Центральна" }, new Library { Id = 2, Name = "Галицька" }]);
            _bookRepository.Setup(r => r.CountCatalogAsync(It.IsAny<CatalogFilter>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
            _bookRepository
                .Setup(r => r.GetCatalogPageAsync(It.IsAny<CatalogFilter>(), It.IsAny<CatalogSortBy>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([Kobzar]);
        }

        [Fact]
        public async Task LoadCommand_FillsFiltersAndFirstPage()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Reader);

            // Act
            await viewModel.LoadCommand.ExecuteAsync(null);

            // Assert
            Assert.Equal([CatalogViewModel.AllGenres, "Поезія", "Роман"], viewModel.Genres);
            Assert.Equal([CatalogViewModel.AllLibraries, "Центральна", "Галицька"], viewModel.Libraries.Select(library => library.Name));
            Assert.Equal(CatalogViewModel.AllLibraries, viewModel.SelectedLibrary?.Name);
            Assert.Equal([Kobzar], viewModel.Books);
            Assert.False(viewModel.HasError);
        }

        [Theory]
        [InlineData(UserRole.Reader, false)]
        [InlineData(UserRole.Librarian, true)]
        [InlineData(UserRole.Administrator, true)]
        public void IsStaff_DependsOnRole(UserRole role, bool isStaff)
        {
            // Act
            var viewModel = CreateViewModel(role);

            // Assert
            Assert.Equal(isStaff, viewModel.IsStaff);
            Assert.Equal(!isStaff, viewModel.IsReader);
        }

        [Fact]
        public async Task SearchCommand_PassesSearchFieldAndFilters()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Reader);
            await viewModel.LoadCommand.ExecuteAsync(null);
            viewModel.SearchText = "  Шевченко ";
            viewModel.SelectedSearchField = viewModel.SearchFields.Single(field => field.Value == CatalogSearchField.Author);
            viewModel.YearText = "1840";

            // Act
            await viewModel.SearchCommand.ExecuteAsync(null);

            // Assert
            var expected = new CatalogFilter(null, 1840, "Шевченко", CatalogSearchField.Author, null);
            _bookRepository.Verify(r => r.GetCatalogPageAsync(expected, CatalogSortBy.Title, 0, CatalogViewModel.PageSize, It.IsAny<CancellationToken>()));
        }

        [Fact]
        public async Task SelectedLibraryChanged_ReloadsWithLibraryFilter()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Reader);
            await viewModel.LoadCommand.ExecuteAsync(null);

            // Act
            viewModel.SelectedLibrary = viewModel.Libraries.Single(library => library.Id == 2);
            await Task.Yield();

            // Assert
            var expected = new CatalogFilter(null, null, null, CatalogSearchField.Title, 2);
            _bookRepository.Verify(r => r.GetCatalogPageAsync(expected, It.IsAny<CatalogSortBy>(), 0, It.IsAny<int>(), It.IsAny<CancellationToken>()));
        }

        [Fact]
        public async Task SearchCommand_InvalidYear_ShowsErrorAndKeepsBooks()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Reader);
            await viewModel.LoadCommand.ExecuteAsync(null);
            viewModel.YearText = "рік";

            // Act
            await viewModel.SearchCommand.ExecuteAsync(null);

            // Assert
            Assert.True(viewModel.HasError);
            Assert.Equal([Kobzar], viewModel.Books);
        }

        [Fact]
        public async Task SortCommand_SameColumnTwice_TogglesDirection()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Reader);
            await viewModel.LoadCommand.ExecuteAsync(null);

            // Act
            await viewModel.SortCommand.ExecuteAsync(nameof(CatalogBookDto.Author));
            await viewModel.SortCommand.ExecuteAsync(nameof(CatalogBookDto.Author));

            // Assert
            Assert.Equal(nameof(CatalogBookDto.Author), viewModel.SortColumn);
            Assert.True(viewModel.SortDescending);
            _bookRepository.Verify(r => r.GetCatalogPageAsync(It.IsAny<CatalogFilter>(), CatalogSortBy.Author, 0, It.IsAny<int>(), It.IsAny<CancellationToken>()));
            _bookRepository.Verify(r => r.GetCatalogPageAsync(It.IsAny<CatalogFilter>(), CatalogSortBy.AuthorDescending, 0, It.IsAny<int>(), It.IsAny<CancellationToken>()));
        }

        [Theory]
        [InlineData(nameof(CatalogBookDto.Title), false, CatalogSortBy.Title)]
        [InlineData(nameof(CatalogBookDto.Title), true, CatalogSortBy.TitleDescending)]
        [InlineData(nameof(CatalogBookDto.Genre), true, CatalogSortBy.GenreDescending)]
        [InlineData(nameof(CatalogBookDto.Year), false, CatalogSortBy.YearOldest)]
        [InlineData(nameof(CatalogBookDto.Year), true, CatalogSortBy.YearNewest)]
        public void ToSortBy_MapsColumnAndDirection(string column, bool descending, CatalogSortBy expected)
        {
            Assert.Equal(expected, CatalogViewModel.ToSortBy(column, descending));
        }

        [Fact]
        public void ToSortBy_LibrariesColumn_IsNotSortable()
        {
            Assert.Null(CatalogViewModel.ToSortBy(nameof(CatalogBookDto.Libraries), descending: false));
        }

        [Fact]
        public async Task OpenBookCommand_Reader_OpensDetails()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Reader);

            // Act
            await viewModel.OpenBookCommand.ExecuteAsync(Kobzar);

            // Assert
            _dialogs.Verify(d => d.ShowBookDetails(Kobzar.Id), Times.Once);
            _dialogs.Verify(d => d.ShowBookCopies(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task OpenBookCommand_Librarian_OpensCopies()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Librarian);

            // Act
            await viewModel.OpenBookCommand.ExecuteAsync(Kobzar);

            // Assert
            _dialogs.Verify(d => d.ShowBookCopies(Kobzar.Id), Times.Once);
        }

        [Fact]
        public async Task DeleteBookCommand_Reader_DoesNothing()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Reader);

            // Act
            await viewModel.DeleteBookCommand.ExecuteAsync(Kobzar);

            // Assert
            _dialogs.Verify(d => d.Confirm(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            _bookRepository.Verify(r => r.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteBookCommand_NotConfirmed_DoesNotDelete()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Librarian);
            _dialogs.Setup(d => d.Confirm(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

            // Act
            await viewModel.DeleteBookCommand.ExecuteAsync(Kobzar);

            // Assert
            _bookRepository.Verify(r => r.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteBookCommand_Confirmed_DeletesAndShowsSuccess()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Librarian);
            await viewModel.LoadCommand.ExecuteAsync(null);
            _dialogs.Setup(d => d.Confirm(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            _bookRepository.Setup(r => r.GetByIdAsync(Kobzar.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new Book { Id = Kobzar.Id });
            _bookRepository.Setup(r => r.DeleteAsync(Kobzar.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            // Act
            await viewModel.DeleteBookCommand.ExecuteAsync(Kobzar);

            // Assert
            _bookRepository.Verify(r => r.DeleteAsync(Kobzar.Id, It.IsAny<CancellationToken>()), Times.Once);
            Assert.True(viewModel.IsSuccess);
            Assert.Equal("Книгу «Кобзар» видалено з каталогу.", viewModel.StatusMessage);
        }

        [Fact]
        public async Task DeleteBookCommand_BookHasActiveLoans_ShowsError()
        {
            // Arrange
            var viewModel = CreateViewModel(UserRole.Librarian);
            _dialogs.Setup(d => d.Confirm(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            _bookRepository.Setup(r => r.GetByIdAsync(Kobzar.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new Book { Id = Kobzar.Id });
            _bookRepository.Setup(r => r.HasActiveLoansAsync(Kobzar.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            // Act
            await viewModel.DeleteBookCommand.ExecuteAsync(Kobzar);

            // Assert
            Assert.True(viewModel.HasError);
            _bookRepository.Verify(r => r.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        private CatalogViewModel CreateViewModel(UserRole role)
        {
            var catalogService = new BookCatalogService(
                _bookRepository.Object, _bookCopyRepository.Object, _libraryRepository.Object, NullLogger<BookCatalogService>.Instance);
            var bookCopyService = new BookCopyService(
                _bookRepository.Object, _bookCopyRepository.Object, _libraryRepository.Object, NullLogger<BookCopyService>.Instance);
            var lookupService = new LookupService(
                _bookRepository.Object, _libraryRepository.Object, _bookCopyRepository.Object, NullLogger<LookupService>.Instance);
            var session = Mock.Of<ICurrentUserSession>(s => s.User == new UserDto { UserId = 1, Role = role });

            return new CatalogViewModel(catalogService, bookCopyService, lookupService, session, _dialogs.Object);
        }
    }
}
