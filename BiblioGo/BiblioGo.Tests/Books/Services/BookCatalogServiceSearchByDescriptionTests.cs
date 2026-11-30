using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Interfaces;
using BiblioGo.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Tests.Books.Services
{
    // Unit-тести юз кейсу «Знайти книгу за ключовим словом в описі» (BookCatalogService.SearchByDescriptionAsync)
    public class BookCatalogServiceSearchByDescriptionTests
    {
        private const string ValidKeyword = "війна";

        private readonly Mock<IBookRepository> _bookRepository = new();
        private readonly BookCatalogService _service;

        public BookCatalogServiceSearchByDescriptionTests()
        {
            _service = new BookCatalogService(
                _bookRepository.Object,
                Mock.Of<IBookCopyRepository>(),
                Mock.Of<ILibraryRepository>(),
                NullLogger<BookCatalogService>.Instance);
        }

        [Fact]
        public async Task SearchByDescriptionAsync_MatchingBooks_ReturnsSuccessWithBooksFromRepository()
        {
            // Arrange
            IReadOnlyList<Book> books = [CreateBook(1, "Собор"), CreateBook(2, "Тигролови")];
            SetupSearchResult(books);

            // Act
            var result = await _service.SearchByDescriptionAsync(ValidKeyword);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(books, result.Value);
        }

        [Fact]
        public async Task SearchByDescriptionAsync_NoMatchingBooks_ReturnsSuccessWithEmptyList()
        {
            // Arrange
            SetupSearchResult([]);

            // Act
            var result = await _service.SearchByDescriptionAsync(ValidKeyword);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(result.Value);
        }

        [Theory]
        [InlineData("  війна")]
        [InlineData("війна  ")]
        [InlineData("\tвійна\r\n")]
        public async Task SearchByDescriptionAsync_KeywordWithSurroundingWhitespace_SearchesByTrimmedKeyword(string keyword)
        {
            // Arrange
            SetupSearchResult([]);

            // Act
            await _service.SearchByDescriptionAsync(keyword);

            // Assert
            _bookRepository.Verify(r => r.SearchByDescriptionAsync(ValidKeyword, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Theory]
        [InlineData(BookCatalogService.MinSearchKeywordLength)]
        [InlineData(BookCatalogService.MaxSearchKeywordLength)]
        public async Task SearchByDescriptionAsync_KeywordLengthOnBoundary_ReturnsSuccess(int keywordLength)
        {
            // Arrange
            SetupSearchResult([]);

            // Act
            var result = await _service.SearchByDescriptionAsync(new string('а', keywordLength));

            // Assert
            Assert.True(result.IsSuccess);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task SearchByDescriptionAsync_KeywordIsMissing_ReturnsFailureWithEnterKeywordMessage(string? keyword)
        {
            // Act
            var result = await _service.SearchByDescriptionAsync(keyword);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal("Введіть ключове слово для пошуку в описі.", result.Error);
        }

        [Theory]
        [InlineData("ві")]
        [InlineData(" в ")]
        public async Task SearchByDescriptionAsync_KeywordTooShort_ReturnsFailureWithMinLengthMessage(string keyword)
        {
            // Act
            var result = await _service.SearchByDescriptionAsync(keyword);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(
                $"Ключове слово має містити щонайменше {BookCatalogService.MinSearchKeywordLength} символи.",
                result.Error);
        }

        [Fact]
        public async Task SearchByDescriptionAsync_KeywordLongerThanMaximum_ReturnsFailureWithMaxLengthMessage()
        {
            // Act
            var result = await _service.SearchByDescriptionAsync(new string('а', BookCatalogService.MaxSearchKeywordLength + 1));

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(
                $"Ключове слово не може бути довшим за {BookCatalogService.MaxSearchKeywordLength} символів.",
                result.Error);
        }

        [Fact]
        public async Task SearchByDescriptionAsync_InvalidKeyword_DoesNotQueryRepository()
        {
            // Act
            await _service.SearchByDescriptionAsync("ві");

            // Assert
            _bookRepository.Verify(
                r => r.SearchByDescriptionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task SearchByDescriptionAsync_SearchCanceled_RethrowsOperationCanceledException()
        {
            // Arrange
            var canceledException = new OperationCanceledException();
            _bookRepository
                .Setup(r => r.SearchByDescriptionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(canceledException);

            // Act
            var exception = await Record.ExceptionAsync(() => _service.SearchByDescriptionAsync(ValidKeyword));

            // Assert
            Assert.Same(canceledException, exception);
        }

        [Fact]
        public async Task SearchByDescriptionAsync_CancellationToken_PassedToRepository()
        {
            // Arrange
            using var cancellationTokenSource = new CancellationTokenSource();
            SetupSearchResult([]);

            // Act
            await _service.SearchByDescriptionAsync(ValidKeyword, cancellationTokenSource.Token);

            // Assert
            _bookRepository.Verify(
                r => r.SearchByDescriptionAsync(ValidKeyword, cancellationTokenSource.Token),
                Times.Once);
        }

        private void SetupSearchResult(IReadOnlyList<Book> books)
        {
            _bookRepository
                .Setup(r => r.SearchByDescriptionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(books);
        }

        private static Book CreateBook(int id, string title)
        {
            return new Book { Id = id, Title = title, Author = "Автор", Genre = "Роман", Year = 1968, Description = "Про війну" };
        }
    }
}
