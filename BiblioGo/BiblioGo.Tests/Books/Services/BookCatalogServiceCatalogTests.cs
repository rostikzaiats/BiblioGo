using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Tests.Books.Services
{
    // Unit-тести юз кейсу «Переглянути каталог книг» (BookCatalogService.GetCatalogAsync, GetGenresAsync)
    public class BookCatalogServiceCatalogTests
    {
        private const string LoadFailedMessage = "Не вдалося завантажити каталог. Спробуйте пізніше.";

        private static readonly CatalogFilter NoFilter = new(null, null, null, CatalogSearchField.Title, null);

        private readonly Mock<IBookRepository> _bookRepository = new();
        private readonly BookCatalogService _service;

        public BookCatalogServiceCatalogTests()
        {
            _service = new BookCatalogService(
                _bookRepository.Object,
                Mock.Of<IBookCopyRepository>(),
                Mock.Of<ILibraryRepository>(),
                NullLogger<BookCatalogService>.Instance);
        }

        [Fact]
        public async Task GetCatalogAsync_DefaultQuery_ReturnsSuccessWithBooksFromRepository()
        {
            // Arrange
            IReadOnlyList<CatalogBookDto> expectedBooks = [CreateBook(1, "Кобзар"), CreateBook(2, "Лісова пісня")];
            SetupCatalog(expectedBooks, totalCount: 2);

            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery());

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(expectedBooks, result.Value.Books);
            Assert.Equal(1, result.Value.PageNumber);
            Assert.Equal(10, result.Value.PageSize);
            Assert.Equal(2, result.Value.TotalCount);
        }

        [Theory]
        [InlineData(0, 10, 0)]
        [InlineData(1, 10, 1)]
        [InlineData(10, 10, 1)]
        [InlineData(11, 10, 2)]
        [InlineData(25, 10, 3)]
        public async Task GetCatalogAsync_TotalCount_CalculatesTotalPages(int totalCount, int pageSize, int expectedTotalPages)
        {
            // Arrange
            SetupCatalog([], totalCount);

            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { PageSize = pageSize });

            // Assert
            Assert.Equal(expectedTotalPages, result.Value.TotalPages);
        }

        [Theory]
        [InlineData(1, 10, 0)]
        [InlineData(2, 10, 10)]
        [InlineData(3, 5, 10)]
        public async Task GetCatalogAsync_PageNumber_SkipsPreviousPages(int pageNumber, int pageSize, int expectedSkip)
        {
            // Arrange
            SetupCatalog([], totalCount: 100);

            // Act
            await _service.GetCatalogAsync(new GetCatalogQuery { PageNumber = pageNumber, PageSize = pageSize });

            // Assert
            _bookRepository.Verify(
                r => r.GetCatalogPageAsync(NoFilter, CatalogSortBy.Title, expectedSkip, pageSize, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetCatalogAsync_FiltersAndSort_PassedToRepository()
        {
            // Arrange
            SetupCatalog([], totalCount: 0);
            var query = new GetCatalogQuery { Genre = "  Поезія ", Year = " 1840 ", SortBy = CatalogSortBy.YearNewest };
            var expectedFilter = new CatalogFilter("Поезія", 1840, null, CatalogSearchField.Title, null);

            // Act
            await _service.GetCatalogAsync(query);

            // Assert
            _bookRepository.Verify(r => r.CountCatalogAsync(expectedFilter, It.IsAny<CancellationToken>()), Times.Once);
            _bookRepository.Verify(
                r => r.GetCatalogPageAsync(expectedFilter, CatalogSortBy.YearNewest, 0, 10, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("", "")]
        [InlineData("   ", "   ")]
        public async Task GetCatalogAsync_EmptyGenreAndYear_SearchesWithoutFilters(string? genre, string? year)
        {
            // Arrange
            SetupCatalog([], totalCount: 0);

            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { Genre = genre, Year = year });

            // Assert
            Assert.True(result.IsSuccess);
            _bookRepository.Verify(r => r.CountCatalogAsync(NoFilter, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetCatalogAsync_NoMatchingBooks_ReturnsSuccessWithEmptyPage()
        {
            // Arrange
            SetupCatalog([], totalCount: 0);

            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { Genre = "Фентезі" });

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(result.Value.Books);
            Assert.Equal(0, result.Value.TotalCount);
            Assert.Equal(0, result.Value.TotalPages);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("18.40")]
        [InlineData("-1840")]
        [InlineData("1 840")]
        public async Task GetCatalogAsync_YearIsNotNumber_ReturnsFailureWithNumberMessage(string year)
        {
            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { Year = year });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("Рік має бути цілим числом, наприклад 1840.", result.Error);
        }

        [Fact]
        public async Task GetCatalogAsync_YearBeforeMinimum_ReturnsFailureWithRangeMessage()
        {
            // Arrange
            var year = (BookCatalogService.MinCatalogYear - 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { Year = year });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal($"Рік має бути від {BookCatalogService.MinCatalogYear} до {DateTime.Now.Year}.", result.Error);
        }

        [Fact]
        public async Task GetCatalogAsync_YearInFuture_ReturnsFailureWithRangeMessage()
        {
            // Arrange
            var year = (DateTime.Now.Year + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { Year = year });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal($"Рік має бути від {BookCatalogService.MinCatalogYear} до {DateTime.Now.Year}.", result.Error);
        }

        [Fact]
        public async Task GetCatalogAsync_YearOnBoundaries_ReturnsSuccess()
        {
            // Arrange
            SetupCatalog([], totalCount: 0);
            var minYear = BookCatalogService.MinCatalogYear.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var maxYear = DateTime.Now.Year.ToString(System.Globalization.CultureInfo.InvariantCulture);

            // Act
            var minResult = await _service.GetCatalogAsync(new GetCatalogQuery { Year = minYear });
            var maxResult = await _service.GetCatalogAsync(new GetCatalogQuery { Year = maxYear });

            // Assert
            Assert.True(minResult.IsSuccess);
            Assert.True(maxResult.IsSuccess);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(BookCatalogService.MaxCatalogPageNumber + 1)]
        public async Task GetCatalogAsync_PageNumberOutOfRange_ReturnsFailureWithPageNumberMessage(int pageNumber)
        {
            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { PageNumber = pageNumber });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal($"Номер сторінки має бути від 1 до {BookCatalogService.MaxCatalogPageNumber}.", result.Error);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(BookCatalogService.MaxCatalogPageSize + 1)]
        public async Task GetCatalogAsync_PageSizeOutOfRange_ReturnsFailureWithPageSizeMessage(int pageSize)
        {
            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { PageSize = pageSize });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal($"Кількість книг на сторінці має бути від 1 до {BookCatalogService.MaxCatalogPageSize}.", result.Error);
        }

        [Fact]
        public async Task GetCatalogAsync_GenreTooLong_ReturnsFailureWithGenreMessage()
        {
            // Arrange
            var tooLongGenre = new string('а', BookCatalogService.MaxCatalogGenreLength + 1);

            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { Genre = tooLongGenre });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal($"Жанр не може бути довшим за {BookCatalogService.MaxCatalogGenreLength} символів.", result.Error);
        }

        [Fact]
        public async Task GetCatalogAsync_UnknownSortOrder_ReturnsFailureWithSortMessage()
        {
            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { SortBy = (CatalogSortBy)99 });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("Оберіть спосіб сортування.", result.Error);
        }

        [Fact]
        public async Task GetCatalogAsync_InvalidQuery_DoesNotQueryRepository()
        {
            // Act
            await _service.GetCatalogAsync(new GetCatalogQuery { Year = "abc" });

            // Assert
            _bookRepository.Verify(
                r => r.CountCatalogAsync(It.IsAny<CatalogFilter>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _bookRepository.Verify(
                r => r.GetCatalogPageAsync(
                    It.IsAny<CatalogFilter>(), It.IsAny<CatalogSortBy>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetCatalogAsync_LoadingCanceled_RethrowsOperationCanceledException()
        {
            // Arrange
            var canceledException = new OperationCanceledException();
            _bookRepository
                .Setup(r => r.CountCatalogAsync(It.IsAny<CatalogFilter>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(canceledException);

            // Act
            var exception = await Record.ExceptionAsync(() => _service.GetCatalogAsync(new GetCatalogQuery()));

            // Assert
            Assert.Same(canceledException, exception);
        }

        [Theory]
        [InlineData(CatalogSearchField.Title)]
        [InlineData(CatalogSearchField.Author)]
        [InlineData(CatalogSearchField.Description)]
        public async Task GetCatalogAsync_SearchAndLibrary_PassedToRepositoryTrimmed(CatalogSearchField searchField)
        {
            // Arrange
            SetupCatalog([], totalCount: 0);
            var query = new GetCatalogQuery { SearchText = "  кобзар ", SearchField = searchField, LibraryId = 3 };
            var expectedFilter = new CatalogFilter(null, null, "кобзар", searchField, 3);

            // Act
            var result = await _service.GetCatalogAsync(query);

            // Assert
            Assert.True(result.IsSuccess);
            _bookRepository.Verify(r => r.CountCatalogAsync(expectedFilter, It.IsAny<CancellationToken>()), Times.Once);
            _bookRepository.Verify(
                r => r.GetCatalogPageAsync(expectedFilter, CatalogSortBy.Title, 0, 10, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Theory]
        [InlineData(CatalogSortBy.TitleDescending)]
        [InlineData(CatalogSortBy.AuthorDescending)]
        [InlineData(CatalogSortBy.Genre)]
        [InlineData(CatalogSortBy.GenreDescending)]
        public async Task GetCatalogAsync_ColumnSortOrders_PassedToRepository(CatalogSortBy sortBy)
        {
            // Arrange
            SetupCatalog([], totalCount: 0);

            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { SortBy = sortBy });

            // Assert
            Assert.True(result.IsSuccess);
            _bookRepository.Verify(
                r => r.GetCatalogPageAsync(NoFilter, sortBy, 0, 10, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetCatalogAsync_SearchTextTooLong_ReturnsFailureWithSearchMessage()
        {
            // Arrange
            var tooLongText = new string('а', BookCatalogService.MaxCatalogSearchLength + 1);

            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { SearchText = tooLongText });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal($"Текст пошуку не може бути довшим за {BookCatalogService.MaxCatalogSearchLength} символів.", result.Error);
        }

        [Fact]
        public async Task GetCatalogAsync_UnknownSearchField_ReturnsFailureWithSearchFieldMessage()
        {
            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { SearchField = (CatalogSearchField)99 });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("Оберіть, де шукати: у назві, авторі чи описі.", result.Error);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task GetCatalogAsync_InvalidLibraryId_ReturnsFailureWithLibraryMessage(int libraryId)
        {
            // Act
            var result = await _service.GetCatalogAsync(new GetCatalogQuery { LibraryId = libraryId });

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("Оберіть бібліотеку зі списку.", result.Error);
        }

        [Fact]
        public async Task GetGenresAsync_GenresExist_ReturnsSuccessWithGenres()
        {
            // Arrange
            IReadOnlyList<string> genres = ["Драма", "Поезія"];
            _bookRepository.Setup(r => r.GetGenresAsync(It.IsAny<CancellationToken>())).ReturnsAsync(genres);

            // Act
            var result = await _service.GetGenresAsync();

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(genres, result.Value);
        }

        private void SetupCatalog(IReadOnlyList<CatalogBookDto> books, int totalCount)
        {
            _bookRepository
                .Setup(r => r.CountCatalogAsync(It.IsAny<CatalogFilter>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(totalCount);
            _bookRepository
                .Setup(r => r.GetCatalogPageAsync(
                    It.IsAny<CatalogFilter>(), It.IsAny<CatalogSortBy>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(books);
        }

        private static CatalogBookDto CreateBook(int id, string title)
        {
            return new CatalogBookDto { Id = id, Title = title, Author = "Автор", Genre = "Поезія", Year = 1840, Libraries = "Центральна" };
        }
    }
}
