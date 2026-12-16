using BiblioGo.Application.Interfaces;
using BiblioGo.Application.Loans.Dtos;
using BiblioGo.Application.Loans.Services;
using BiblioGo.Application.Lookups.Services;
using BiblioGo.Application.Users.Dtos;
using BiblioGo.Domain.Enums;
using BiblioGo.Wpf.Services;
using BiblioGo.Wpf.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BiblioGo.Wpf.Tests.ViewModels
{
    // Unit-тести ViewModel розділу «Видачі» (LoansViewModel): режим за роллю, дії рядка за статусом позики
    public class LoansViewModelTests
    {
        private readonly Mock<IDialogService> _dialogs = new();

        [Theory]
        [InlineData(UserRole.Librarian, true)]
        [InlineData(UserRole.Reader, false)]
        [InlineData(UserRole.Administrator, false)]
        public void JournalMode_OnlyForLibrarian(UserRole role, bool isJournal)
        {
            // Act
            var viewModel = CreateViewModel(new UserDto { UserId = 1, Role = role });

            // Assert
            Assert.Equal(isJournal, viewModel.IsLibrarian);
            Assert.Equal(isJournal, viewModel.IsJournalMode);
            Assert.Equal(!isJournal, viewModel.IsMyLoansMode);
        }

        [Fact]
        public async Task LoadCommand_NotSignedIn_ShowsError()
        {
            // Arrange
            var viewModel = CreateViewModel(user: null);

            // Act
            await viewModel.LoadCommand.ExecuteAsync(null);

            // Assert
            Assert.True(viewModel.HasError);
            Assert.Equal("Спочатку увійдіть у систему.", viewModel.StatusMessage);
        }

        [Fact]
        public void IsMyLoansMode_Set_SwitchesMode()
        {
            // Arrange
            var viewModel = CreateViewModel(new UserDto { UserId = 1, Role = UserRole.Librarian });

            // Act
            viewModel.IsMyLoansMode = true;

            // Assert
            Assert.False(viewModel.IsJournalMode);
        }

        [Theory]
        [InlineData(LoanStatus.Requested, true, false, true)]
        [InlineData(LoanStatus.Issued, false, true, false)]
        [InlineData(LoanStatus.Returned, false, false, true)]
        public void JournalRow_ActionsDependOnStatus(LoanStatus status, bool isRequested, bool isIssued, bool canChangeCopyStatus)
        {
            // Act
            var row = new JournalRow(new LoanJournalItemDto { LoanId = 5, Status = status });

            // Assert
            Assert.Equal(isRequested, row.IsRequested);
            Assert.Equal(isIssued, row.IsIssued);
            Assert.Equal(canChangeCopyStatus, row.CanChangeCopyStatus);
        }

        [Fact]
        public void JournalRow_Overdue_ShowsOverdueStatus()
        {
            // Act
            var row = new JournalRow(new LoanJournalItemDto { Status = LoanStatus.Issued, IsOverdue = true });

            // Assert
            Assert.Equal("Прострочено", row.StatusText);
        }

        [Fact]
        public async Task ReturnBookCommand_OpensReturnDialogForLoan()
        {
            // Arrange
            var viewModel = CreateViewModel(new UserDto { UserId = 1, Role = UserRole.Reader });

            // Act
            await viewModel.ReturnBookCommand.ExecuteAsync(new JournalRow(new LoanJournalItemDto { LoanId = 42, Status = LoanStatus.Issued }));

            // Assert
            _dialogs.Verify(d => d.ShowReturnBook(42), Times.Once);
        }

        private LoansViewModel CreateViewModel(UserDto? user)
        {
            var bookRepository = Mock.Of<IBookRepository>();
            var bookCopyRepository = Mock.Of<IBookCopyRepository>();
            var loanService = new LoanService(
                Mock.Of<ILoanRepository>(), bookCopyRepository, Mock.Of<IUserRepository>(), NullLogger<LoanService>.Instance);
            var lookupService = new LookupService(
                bookRepository, Mock.Of<ILibraryRepository>(), bookCopyRepository, NullLogger<LookupService>.Instance);
            var session = new Mock<ICurrentUserSession>();
            session.Setup(s => s.User).Returns(user);

            return new LoansViewModel(loanService, lookupService, session.Object, _dialogs.Object);
        }
    }
}
