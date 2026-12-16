using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Interfaces;
using BiblioGo.Domain.Entities;
using BiblioGo.Domain.Enums;
using BiblioGo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BiblioGo.Infrastructure.Repositories
{
    // Репозиторій таблиці Books
    public class BookRepository : IBookRepository
    {
        private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;

        public BookRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        // Use case 1: сторінка каталогу. Сортування завжди має другий ключ, щоб порядок між сторінками був стабільним.
        // Для кожної книги на сторінці додаємо назви активних філій, де є її не списані примірники
        public async Task<IReadOnlyList<CatalogBookDto>> GetCatalogPageAsync(
            CatalogFilter filter,
            CatalogSortBy sortBy,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var books = ApplyCatalogFilters(context.Books.AsNoTracking(), context.BookCopies, filter);

            IOrderedQueryable<Book> sorted = sortBy switch
            {
                CatalogSortBy.Author => books.OrderBy(book => book.Author).ThenBy(book => book.Title),
                CatalogSortBy.AuthorDescending => books.OrderByDescending(book => book.Author).ThenBy(book => book.Title),
                CatalogSortBy.TitleDescending => books.OrderByDescending(book => book.Title).ThenBy(book => book.Author),
                CatalogSortBy.Genre => books.OrderBy(book => book.Genre).ThenBy(book => book.Title),
                CatalogSortBy.GenreDescending => books.OrderByDescending(book => book.Genre).ThenBy(book => book.Title),
                CatalogSortBy.YearNewest => books.OrderByDescending(book => book.Year).ThenBy(book => book.Title),
                CatalogSortBy.YearOldest => books.OrderBy(book => book.Year).ThenBy(book => book.Title),
                _ => books.OrderBy(book => book.Title).ThenBy(book => book.Author)
            };

            var page = await sorted
                .ThenBy(book => book.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync(cancellationToken);

            var bookIds = page.Select(book => book.Id).ToList();
            var libraryNames = await context.BookCopies
                .AsNoTracking()
                .Where(copy => bookIds.Contains(copy.BookId)
                    && copy.Status != BookCopyStatus.WrittenOff
                    && copy.Library.IsActive)
                .Select(copy => new { copy.BookId, copy.Library.Name })
                .Distinct()
                .ToListAsync(cancellationToken);

            var librariesByBook = libraryNames
                .GroupBy(item => item.BookId)
                .ToDictionary(
                    group => group.Key,
                    group => string.Join(", ", group.Select(item => item.Name).OrderBy(name => name, StringComparer.CurrentCulture)));

            return page
                .Select(book => new CatalogBookDto
                {
                    Id = book.Id,
                    Title = book.Title,
                    Author = book.Author,
                    Genre = book.Genre,
                    Year = book.Year,
                    Description = book.Description,
                    Libraries = librariesByBook.GetValueOrDefault(book.Id, string.Empty)
                })
                .ToList();
        }

        // Use case 1: кількість книг під фільтрами
        public async Task<int> CountCatalogAsync(CatalogFilter filter, CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await ApplyCatalogFilters(context.Books, context.BookCopies, filter).CountAsync(cancellationToken);
        }

        // Use case 1: різні жанри для випадайки
        public async Task<IReadOnlyList<string>> GetGenresAsync(CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Books
                .Where(book => book.Genre != string.Empty)
                .Select(book => book.Genre)
                .Distinct()
                .OrderBy(genre => genre)
                .ToListAsync(cancellationToken);
        }

        // Для випадайок: усі книги, відсортовані за назвою та автором
        public async Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Books
                .AsNoTracking()
                .OrderBy(book => book.Title)
                .ThenBy(book => book.Author)
                .ToListAsync(cancellationToken);
        }

        // Use case «Популярні книги»: групуємо видачі за книгою. Статус Requested не рахуємо: книгу ще не видали,
        // а IssueDate такої заявки містить лише час її подання
        public async Task<IReadOnlyList<PopularBookDto>> GetPopularAsync(DateTime? issuedFrom, int top, CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var loans = context.Loans
                .AsNoTracking()
                .Where(loan => loan.Status != LoanStatus.Requested);

            if (issuedFrom is not null)
            {
                loans = loans.Where(loan => loan.IssueDate >= issuedFrom);
            }

            return await loans
                .GroupBy(loan => new
                {
                    loan.BookCopy.Book.Id,
                    loan.BookCopy.Book.Title,
                    loan.BookCopy.Book.Author,
                    loan.BookCopy.Book.Genre,
                    loan.BookCopy.Book.Year
                })
                .Select(group => new PopularBookDto
                {
                    BookId = group.Key.Id,
                    Title = group.Key.Title,
                    Author = group.Key.Author,
                    Genre = group.Key.Genre,
                    Year = group.Key.Year,
                    IssueCount = group.Count()
                })
                .OrderByDescending(book => book.IssueCount)
                .ThenBy(book => book.Title)
                .ThenBy(book => book.BookId)
                .Take(top)
                .ToListAsync(cancellationToken);
        }

        // Use case «Схожі книги»: інші книги того ж автора або жанру (ILIKE без % — точний збіг без урахування регістру).
        // Спочатку книги того ж автора і жанру, потім лише того ж автора, потім лише того ж жанру
        public async Task<IReadOnlyList<SimilarBookDto>> GetSimilarAsync(
            int bookId,
            string author,
            string genre,
            int top,
            CancellationToken cancellationToken = default)
        {
            var hasAuthor = !string.IsNullOrWhiteSpace(author);
            var hasGenre = !string.IsNullOrWhiteSpace(genre);
            var authorPattern = hasAuthor ? EscapeLikePattern(author.Trim()) : string.Empty;
            var genrePattern = hasGenre ? EscapeLikePattern(genre.Trim()) : string.Empty;

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Books
                .AsNoTracking()
                .Where(book => book.Id != bookId
                    && ((hasAuthor && EF.Functions.ILike(book.Author, authorPattern))
                        || (hasGenre && EF.Functions.ILike(book.Genre, genrePattern))))
                .OrderByDescending(book => hasAuthor && EF.Functions.ILike(book.Author, authorPattern))
                .ThenByDescending(book => hasGenre && EF.Functions.ILike(book.Genre, genrePattern))
                .ThenBy(book => book.Title)
                .ThenBy(book => book.Id)
                .Take(top)
                .Select(book => new SimilarBookDto
                {
                    BookId = book.Id,
                    Title = book.Title,
                    Author = book.Author,
                    Genre = book.Genre,
                    Year = book.Year,
                    SameAuthor = hasAuthor && EF.Functions.ILike(book.Author, authorPattern),
                    SameGenre = hasGenre && EF.Functions.ILike(book.Genre, genrePattern)
                })
                .ToListAsync(cancellationToken);
        }

        // Use case 2: пошук за назвою (PostgreSQL ILIKE — без урахування регістру)
        public async Task<IReadOnlyList<Book>> SearchByTitleAsync(string title, CancellationToken cancellationToken = default)
        {
            var pattern = $"%{EscapeLikePattern(title)}%";

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Books
                .AsNoTracking()
                .Where(book => EF.Functions.ILike(book.Title, pattern))
                .OrderBy(book => book.Title)
                .ToListAsync(cancellationToken);
        }

        // Use case 3: пошук за автором (PostgreSQL ILIKE — без урахування регістру)
        public async Task<IReadOnlyList<Book>> SearchByAuthorAsync(string author, CancellationToken cancellationToken = default)
        {
            var pattern = $"%{EscapeLikePattern(author)}%";

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Books
                .AsNoTracking()
                .Where(book => EF.Functions.ILike(book.Author, pattern))
                .OrderBy(book => book.Author)
                .ThenBy(book => book.Title)
                .ToListAsync(cancellationToken);
        }

        // Use case «Знайти книгу за ключовим словом в описі» (PostgreSQL ILIKE — без урахування регістру)
        public async Task<IReadOnlyList<Book>> SearchByDescriptionAsync(string keyword, CancellationToken cancellationToken = default)
        {
            var pattern = $"%{EscapeLikePattern(keyword)}%";

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Books
                .AsNoTracking()
                .Where(book => EF.Functions.ILike(book.Description, pattern))
                .OrderBy(book => book.Title)
                .ThenBy(book => book.Id)
                .ToListAsync(cancellationToken);
        }

        // Use case 8: книга за ідентифікатором
        public async Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(book => book.Id == id, cancellationToken);
        }

        // Фонд, use case 1: чи є книга з такою назвою та автором (ILIKE без % — точний збіг без урахування регістру)
        public async Task<bool> ExistsAsync(string title, string author, CancellationToken cancellationToken = default)
        {
            var titlePattern = EscapeLikePattern(title);
            var authorPattern = EscapeLikePattern(author);

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Books
                .AnyAsync(
                    book => EF.Functions.ILike(book.Title, titlePattern) && EF.Functions.ILike(book.Author, authorPattern),
                    cancellationToken);
        }

        // Фонд, use case 1: додати книгу до каталогу
        public async Task<int> AddAsync(Book book, CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            context.Books.Add(book);
            await context.SaveChangesAsync(cancellationToken);

            return book.Id;
        }

        // Фонд, use case 2: чи є інша книга (з іншим Id) з такою назвою та автором
        public async Task<bool> ExistsAnotherAsync(string title, string author, int excludedBookId, CancellationToken cancellationToken = default)
        {
            var titlePattern = EscapeLikePattern(title);
            var authorPattern = EscapeLikePattern(author);

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Books
                .AnyAsync(
                    book => book.Id != excludedBookId
                        && EF.Functions.ILike(book.Title, titlePattern)
                        && EF.Functions.ILike(book.Author, authorPattern),
                    cancellationToken);
        }

        // Фонд, use case 2: оновити дані книги одним UPDATE; false, якщо книги з таким Id немає
        public async Task<bool> UpdateAsync(Book book, CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var updatedRows = await context.Books
                .Where(existing => existing.Id == book.Id)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(existing => existing.Title, book.Title)
                        .SetProperty(existing => existing.Author, book.Author)
                        .SetProperty(existing => existing.Genre, book.Genre)
                        .SetProperty(existing => existing.Year, book.Year)
                        .SetProperty(existing => existing.Description, book.Description),
                    cancellationToken);

            return updatedRows > 0;
        }

        // Жанр порівнюється повністю, але без урахування регістру (ILIKE без % — точний збіг)
        // Фонд, use case 3: чи є по книзі активні позики
        public async Task<bool> HasActiveLoansAsync(int bookId, CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Loans
                .AnyAsync(
                    loan => loan.BookCopy.BookId == bookId
                        && (loan.Status == LoanStatus.Requested || loan.Status == LoanStatus.Issued),
                    cancellationToken);
        }

        // Фонд, use case 3: один DELETE; примірники та їхні (вже завершені) позики видаляє каскад у БД
        public async Task<bool> DeleteAsync(int bookId, CancellationToken cancellationToken = default)
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            var deletedRows = await context.Books
                .Where(book => book.Id == bookId)
                .ExecuteDeleteAsync(cancellationToken);

            return deletedRows > 0;
        }

        private static IQueryable<Book> ApplyCatalogFilters(IQueryable<Book> books, IQueryable<BookCopy> copies, CatalogFilter filter)
        {
            if (filter.Genre is not null)
            {
                var genrePattern = EscapeLikePattern(filter.Genre);
                books = books.Where(book => EF.Functions.ILike(book.Genre, genrePattern));
            }

            if (filter.Year is not null)
            {
                books = books.Where(book => book.Year == filter.Year);
            }

            // Пошук — входження підрядка без урахування регістру (PostgreSQL ILIKE) у вибраному полі
            if (filter.SearchText is not null)
            {
                var pattern = $"%{EscapeLikePattern(filter.SearchText)}%";
                books = filter.SearchField switch
                {
                    CatalogSearchField.Author => books.Where(book => EF.Functions.ILike(book.Author, pattern)),
                    CatalogSearchField.Description => books.Where(book => EF.Functions.ILike(book.Description, pattern)),
                    _ => books.Where(book => EF.Functions.ILike(book.Title, pattern))
                };
            }

            // Філія: лишаємо книги, які мають у ній хоча б один не списаний примірник
            if (filter.LibraryId is not null)
            {
                var libraryId = filter.LibraryId.Value;
                books = books.Where(book => copies.Any(copy =>
                    copy.BookId == book.Id
                    && copy.LibraryId == libraryId
                    && copy.Status != BookCopyStatus.WrittenOff));
            }

            return books;
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace(@"\", @"\\", StringComparison.Ordinal)
                .Replace("%", @"\%", StringComparison.Ordinal)
                .Replace("_", @"\_", StringComparison.Ordinal);
        }
    }
}
