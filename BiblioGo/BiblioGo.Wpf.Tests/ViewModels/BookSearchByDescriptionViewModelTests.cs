using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Interfaces;
using BiblioGo.Domain.Entities;
using BiblioGo.Wpf.Navigation;
using BiblioGo.Wpf.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Wpf.Tests.ViewModels
{
    // Unit-тести ViewModel юз кейсу «Знайти книгу за ключовим словом в описі» (BookSearchByDescriptionViewModel):
    // прив'язане поле Keyword, команда SearchCommand та її CanExecute, статус і помилки
    public class BookSearchByDescriptionViewModelTests
    {
        private readonly Mock<IBookRepository> _bookRepository = new();
        private readonly Mock<IBookDetailsNavigator> _navigator = new();
        private readonly BookSearchByDescriptionViewModel _viewModel;

        public BookSearchByDescriptionViewModelTests()
        {
            var catalogService = new BookCatalogService(
                _bookRepository.Object,
                Mock.Of<IBookCopyRepository>(),
                Mock.Of<ILibraryRepository>(),
                NullLogger<BookCatalogService>.Instance);

            _viewModel = new BookSearchByDescriptionViewModel(catalogService, _navigator.Object);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void SearchCommand_KeywordIsEmpty_CannotExecute(string keyword)
        {
            // Act
            _viewModel.Keyword = keyword;

            // Assert
            Assert.False(_viewModel.SearchCommand.CanExecute(null));
        }

        [Fact]
        public void SearchCommand_KeywordEntered_CanExecute()
        {
            // Act
            _viewModel.Keyword = "війна";

            // Assert
            Assert.True(_viewModel.SearchCommand.CanExecute(null));
        }

        [Fact]
        public void Keyword_Changed_NotifiesSearchCommand()
        {
            // Arrange
            var canExecuteChanged = false;
            _viewModel.SearchCommand.CanExecuteChanged += (_, _) => canExecuteChanged = true;

            // Act
            _viewModel.Keyword = "війна";

            // Assert
            Assert.True(canExecuteChanged);
        }

        [Fact]
        public async Task SearchCommand_BooksFound_FillsBooksAndShowsCount()
        {
            // Arrange
            IReadOnlyList<Book> books = [CreateBook(1, "Собор"), CreateBook(2, "Тигролови")];
            SetupSearchResult(books);
            _viewModel.Keyword = "війна";

            // Act
            await _viewModel.SearchCommand.ExecuteAsync(null);

            // Assert
            Assert.Equal(books, _viewModel.Books);
            Assert.False(_viewModel.HasError);
            Assert.Equal("Знайдено книг: 2", _viewModel.StatusMessage);
            _bookRepository.Verify(r => r.SearchByDescriptionAsync("війна", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public void EmptyListText_BeforeSearch_TellsWhatToDo()
        {
            // Assert
            Assert.Equal("Введіть слово з опису книги, наприклад «кохання», і натисніть «Знайти»", _viewModel.EmptyListText);
        }

        [Fact]
        public async Task SearchCommand_NoBooksFound_ShowsNotFoundMessageInEmptyTable()
        {
            // Arrange
            SetupSearchResult([]);
            _viewModel.Keyword = "дракон";

            // Act
            await _viewModel.SearchCommand.ExecuteAsync(null);

            // Assert
            Assert.Empty(_viewModel.Books);
            Assert.Equal("Книг з таким словом в описі не знайдено. Спробуйте інше слово", _viewModel.EmptyListText);
            Assert.Equal(string.Empty, _viewModel.StatusMessage);
        }

        [Fact]
        public void OpenBookDetailsCommand_BookActivated_OpensDetailsOfThatBook()
        {
            // Act
            _viewModel.OpenBookDetailsCommand.Execute(CreateBook(5, "Собор"));

            // Assert
            _navigator.Verify(n => n.ShowBookDetails(5), Times.Once);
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
        public async Task SearchCommand_KeywordTooShort_ShowsServiceErrorAsError()
        {
            // Arrange
            _viewModel.Keyword = "ві";

            // Act
            await _viewModel.SearchCommand.ExecuteAsync(null);

            // Assert
            Assert.True(_viewModel.HasError);
            Assert.Equal(
                $"Ключове слово має містити щонайменше {BookCatalogService.MinSearchKeywordLength} символи.",
                _viewModel.StatusMessage);
            Assert.Empty(_viewModel.Books);
        }

        [Fact]
        public async Task SearchCommand_SuccessAfterError_ClearsErrorState()
        {
            // Arrange
            SetupSearchResult([CreateBook(1, "Собор")]);
            _viewModel.Keyword = "ві";
            await _viewModel.SearchCommand.ExecuteAsync(null);
            _viewModel.Keyword = "війна";

            // Act
            await _viewModel.SearchCommand.ExecuteAsync(null);

            // Assert
            Assert.False(_viewModel.HasError);
            Assert.Single(_viewModel.Books);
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
