using BiblioGo.Application.Books.Services;
using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Domain.Entities;
using BiblioGo.Domain.Enums;
using BiblioGo.Wpf.Services;
using BiblioGo.Wpf.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Wpf.Tests.ViewModels
{
    // Unit-тести ViewModel вікна «Примірники книги» (BookCopiesViewModel): лічильники, таблиця, списання
    public class BookCopiesViewModelTests
    {
        private const int BookId = 7;
        private static readonly Library Central = new() { Id = 1, Name = "Центральна" };
        private static readonly Book Kobzar = new() { Id = BookId, Title = "Кобзар", Author = "Тарас Шевченко" };

        private readonly Mock<IBookRepository> _bookRepository = new();
        private readonly Mock<IBookCopyRepository> _bookCopyRepository = new();
        private readonly Mock<ILibraryRepository> _libraryRepository = new();
        private readonly Mock<IDialogService> _dialogs = new();
        private readonly BookCopiesViewModel _viewModel;

        public BookCopiesViewModelTests()
        {
            _libraryRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([Central]);
            _bookRepository.Setup(r => r.GetByIdAsync(BookId, It.IsAny<CancellationToken>())).ReturnsAsync(Kobzar);
            _bookCopyRepository
                .Setup(r => r.CountByStatusAsync(BookId, It.IsAny<int?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<BookCopyStatus, int>
                {
                    [BookCopyStatus.Available] = 2,
                    [BookCopyStatus.Issued] = 1,
                    [BookCopyStatus.WrittenOff] = 1
                });
            _bookCopyRepository
                .Setup(r => r.GetByBookAsync(BookId, It.IsAny<int?>(), It.IsAny<BookCopyStatus?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(
                [
                    CreateCopy(11, 1001, BookCopyStatus.Available),
                    CreateCopy(12, 1002, BookCopyStatus.Issued)
                ]);

            var bookCopyService = new BookCopyService(
                _bookRepository.Object, _bookCopyRepository.Object, _libraryRepository.Object, NullLogger<BookCopyService>.Instance);
            var lookupService = new LookupService(
                _bookRepository.Object, _libraryRepository.Object, _bookCopyRepository.Object, NullLogger<LookupService>.Instance);

            _viewModel = new BookCopiesViewModel(bookCopyService, lookupService, _dialogs.Object) { BookId = BookId };
        }

        [Fact]
        public async Task LoadCommand_ShowsStockAndCopies()
        {
            // Act
            await _viewModel.LoadCommand.ExecuteAsync(null);

            // Assert
            Assert.Equal("Кобзар", _viewModel.Title);
            Assert.Equal("Тарас Шевченко", _viewModel.Author);
            Assert.Equal(2, _viewModel.AvailableCopies);
            Assert.Equal(1, _viewModel.IssuedCopies);
            Assert.Equal(1, _viewModel.WrittenOffCopies);
            Assert.Equal(["Доступний", "Виданий"], _viewModel.Copies.Select(copy => copy.StatusText));
            Assert.Equal([true, false], _viewModel.Copies.Select(copy => copy.CanWriteOff));
            Assert.Equal([true, false], _viewModel.Copies.Select(copy => copy.CanChangeStatus));
            Assert.False(_viewModel.HasError);
        }

        [Fact]
        public async Task SelectedStatusChanged_ReloadsWithStatusFilter()
        {
            // Arrange
            await _viewModel.LoadCommand.ExecuteAsync(null);

            // Act
            _viewModel.SelectedStatus = _viewModel.Statuses.Single(status => status.Value == BookCopyStatus.Issued);
            await Task.Yield();

            // Assert
            _bookCopyRepository.Verify(r => r.GetByBookAsync(BookId, null, BookCopyStatus.Issued, It.IsAny<CancellationToken>()));
        }

        [Fact]
        public async Task WriteOffCommand_NotConfirmed_DoesNotWriteOff()
        {
            // Arrange
            await _viewModel.LoadCommand.ExecuteAsync(null);
            _dialogs.Setup(d => d.Confirm(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

            // Act
            await _viewModel.WriteOffCommand.ExecuteAsync(_viewModel.Copies[0]);

            // Assert
            _bookCopyRepository.Verify(
                r => r.SetStatusAsync(It.IsAny<int>(), It.IsAny<BookCopyStatus>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task WriteOffCommand_Confirmed_WritesOffAndShowsSuccess()
        {
            // Arrange
            await _viewModel.LoadCommand.ExecuteAsync(null);
            _dialogs.Setup(d => d.Confirm(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            _bookCopyRepository.Setup(r => r.GetByIdAsync(11, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateCopy(11, 1001, BookCopyStatus.Available));
            _bookCopyRepository.Setup(r => r.SetStatusAsync(11, BookCopyStatus.WrittenOff, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            await _viewModel.WriteOffCommand.ExecuteAsync(_viewModel.Copies[0]);

            // Assert
            _bookCopyRepository.Verify(r => r.SetStatusAsync(11, BookCopyStatus.WrittenOff, It.IsAny<CancellationToken>()), Times.Once);
            Assert.True(_viewModel.IsSuccess);
            Assert.Equal("Примірник №1001 списано.", _viewModel.StatusMessage);
        }

        [Fact]
        public async Task ChangeStatusCommand_OpensDialogWithInventoryNumber()
        {
            // Arrange
            await _viewModel.LoadCommand.ExecuteAsync(null);

            // Act
            await _viewModel.ChangeStatusCommand.ExecuteAsync(_viewModel.Copies[1]);

            // Assert
            _dialogs.Verify(d => d.ShowChangeCopyStatus(1002), Times.Once);
        }

        private static BookCopy CreateCopy(int id, int inventoryNumber, BookCopyStatus status)
        {
            return new BookCopy
            {
                Id = id, BookId = BookId, Book = Kobzar, InventoryNumber = inventoryNumber,
                Status = status, LibraryId = Central.Id, Library = Central
            };
        }
    }
}
