using System.Globalization;
using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Application.Common;
using BiblioGo.Application.Interfaces;
using BiblioGo.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace BiblioGo.Application.Books.Services
{
    // Сервіс підсистеми «Каталог та пошук книг»: валідація вхідних даних, логування, звернення до репозиторію.
    // Помилка валідації повертається як неуспішний Result, а не виняток
    public class BookCatalogService
    {
        public const int MinSearchTitleLength = 2;
        public const int MaxSearchTitleLength = 200;
        public const int MinSearchAuthorLength = 2;
        public const int MaxSearchAuthorLength = 100;
        public const int MaxCatalogPageSize = 50;
        public const int MaxCatalogPageNumber = 100_000;
        public const int MaxCatalogGenreLength = 50;
        public const int MinCatalogYear = 1000;
        public const int MaxCatalogSearchLength = 200;
        public const int MaxPopularBooksTop = 50;
        public const int MaxSimilarBooksTop = 20;
        public const int MinSearchKeywordLength = 3;
        public const int MaxSearchKeywordLength = 100;

        private readonly IBookRepository _bookRepository;
        private readonly IBookCopyRepository _bookCopyRepository;
        private readonly ILibraryRepository _libraryRepository;
        private readonly ILogger<BookCatalogService> _logger;

        public BookCatalogService(
            IBookRepository bookRepository,
            IBookCopyRepository bookCopyRepository,
            ILibraryRepository libraryRepository,
            ILogger<BookCatalogService> logger)
        {
            _bookRepository = bookRepository;
            _bookCopyRepository = bookCopyRepository;
            _libraryRepository = libraryRepository;
            _logger = logger;
        }

        // Use case 2: знайти книгу за назвою
        public async Task<Result<IReadOnlyList<Book>>> SearchByTitleAsync(string? title, CancellationToken cancellationToken = default)
        {
            var searchTitle = title?.Trim() ?? string.Empty;
            var validationError = ValidateSearchTitle(searchTitle);

            if (validationError is not null)
            {
                _logger.LogWarning("Book search by title {Title} rejected: {ValidationError}", title, validationError);
                return Result.Failure<IReadOnlyList<Book>>(validationError);
            }

            _logger.LogInformation("Searching books by title {Title}", searchTitle);

            var books = await _bookRepository.SearchByTitleAsync(searchTitle, cancellationToken);

            _logger.LogInformation("Found {BookCount} book(s) by title {Title}", books.Count, searchTitle);

            return Result.Success(books);
        }

        // Use case 3: знайти книгу за автором
        public async Task<Result<IReadOnlyList<Book>>> SearchByAuthorAsync(string? author, CancellationToken cancellationToken = default)
        {
            var searchAuthor = author?.Trim() ?? string.Empty;
            var validationError = ValidateSearchAuthor(searchAuthor);

            if (validationError is not null)
            {
                _logger.LogWarning("Book search by author {Author} rejected: {ValidationError}", author, validationError);
                return Result.Failure<IReadOnlyList<Book>>(validationError);
            }

            _logger.LogInformation("Searching books by author {Author}", searchAuthor);

            var books = await _bookRepository.SearchByAuthorAsync(searchAuthor, cancellationToken);

            _logger.LogInformation("Found {BookCount} book(s) by author {Author}", books.Count, searchAuthor);

            return Result.Success(books);
        }

        // Use case «Знайти книгу за ключовим словом в описі»: наприклад, «війна» чи «кохання»
        public async Task<Result<IReadOnlyList<Book>>> SearchByDescriptionAsync(string? keyword, CancellationToken cancellationToken = default)
        {
            var searchKeyword = keyword?.Trim() ?? string.Empty;
            var validationError = ValidateSearchKeyword(searchKeyword);

            if (validationError is not null)
            {
                _logger.LogWarning("Book search by description keyword {Keyword} rejected: {ValidationError}", keyword, validationError);
                return Result.Failure<IReadOnlyList<Book>>(validationError);
            }

            _logger.LogInformation("Searching books by description keyword {Keyword}", searchKeyword);

            var books = await _bookRepository.SearchByDescriptionAsync(searchKeyword, cancellationToken);

            _logger.LogInformation("Found {BookCount} book(s) by description keyword {Keyword}", books.Count, searchKeyword);

            return Result.Success(books);
        }

        // Use case 8: переглянути інформацію про книгу (опис + де і скільки вільних примірників)
        public async Task<Result<BookDetailsDto>> GetBookDetailsAsync(int bookId, CancellationToken cancellationToken = default)
        {
            if (bookId <= 0)
            {
                const string validationError = "Оберіть книгу.";
                _logger.LogWarning("Book details for {BookId} rejected: {ValidationError}", bookId, validationError);
                return Result.Failure<BookDetailsDto>(validationError);
            }

            _logger.LogInformation("Loading details of book {BookId}", bookId);

            var book = await _bookRepository.GetByIdAsync(bookId, cancellationToken);

            if (book is null)
            {
                _logger.LogWarning("Book details rejected: book {BookId} not found", bookId);
                return Result.Failure<BookDetailsDto>("Книгу не знайдено.");
            }

            var loanableCopies = await _bookCopyRepository.GetLoanableByBookAsync(bookId, cancellationToken);
            var issuedCopies = await _bookCopyRepository.CountIssuedByBookAsync(bookId, cancellationToken);
            var details = CreateDetails(book, loanableCopies, issuedCopies);

            _logger.LogInformation(
                "Loaded details of book {BookId}: {AvailableCopies} available, {IssuedCopies} issued",
                bookId,
                details.AvailableCopies,
                details.IssuedCopies);

            return Result.Success(details);
        }

        // Групуємо вільні примірники за філіями (філії з найбільшою кількістю — першими)
        private static BookDetailsDto CreateDetails(Book book, IReadOnlyList<BookCopy> availableCopies, int issuedCopies)
        {
            return new BookDetailsDto
            {
                Id = book.Id,
                Title = book.Title,
                Author = book.Author,
                Genre = book.Genre,
                Year = book.Year,
                Description = book.Description,
                AvailableCopies = availableCopies.Count,
                IssuedCopies = issuedCopies,
                AvailableInLibraries = availableCopies
                    .GroupBy(copy => copy.LibraryId)
                    .Select(group => new LibraryAvailabilityDto
                    {
                        LibraryName = group.First().Library.Name,
                        Address = group.First().Library.Address,
                        AvailableCopies = group.Count()
                    })
                    .OrderByDescending(library => library.AvailableCopies)
                    .ThenBy(library => library.LibraryName, StringComparer.CurrentCulture)
                    .ToList()
            };
        }

        // Use case 1: переглянути каталог книг (пошук за назвою/автором/описом, фільтр за жанром, роком і філією,
        // сортування, сторінки)
        public async Task<Result<CatalogPageDto>> GetCatalogAsync(GetCatalogQuery query, CancellationToken cancellationToken = default)
        {
            var genre = string.IsNullOrWhiteSpace(query.Genre) ? null : query.Genre.Trim();
            var searchText = string.IsNullOrWhiteSpace(query.SearchText) ? null : query.SearchText.Trim();
            var validationError = ValidateCatalogQuery(query, genre, searchText, out var year);

            if (validationError is not null)
            {
                _logger.LogWarning(
                    "Catalog view rejected: {ValidationError} (page {PageNumber}, size {PageSize}, genre {Genre}, year {Year}, library {LibraryId}, sort {SortBy})",
                    validationError,
                    query.PageNumber,
                    query.PageSize,
                    query.Genre,
                    query.Year,
                    query.LibraryId,
                    query.SortBy);
                return Result.Failure<CatalogPageDto>(validationError);
            }

            var filter = new CatalogFilter(genre, year, searchText, query.SearchField, query.LibraryId);

            _logger.LogInformation(
                "Loading catalog page {PageNumber} (genre {Genre}, year {Year}, search {SearchField} {SearchText}, library {LibraryId}, sort {SortBy})",
                query.PageNumber,
                genre,
                year,
                query.SearchField,
                searchText,
                query.LibraryId,
                query.SortBy);

            var totalCount = await _bookRepository.CountCatalogAsync(filter, cancellationToken);
            var skip = (query.PageNumber - 1) * query.PageSize;
            var books = await _bookRepository.GetCatalogPageAsync(filter, query.SortBy, skip, query.PageSize, cancellationToken);

            _logger.LogInformation(
                "Loaded catalog page {PageNumber}: {BookCount} of {TotalCount} book(s)",
                query.PageNumber,
                books.Count,
                totalCount);

            return Result.Success(new CatalogPageDto
            {
                Books = books,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
                TotalCount = totalCount,
                TotalPages = (totalCount + query.PageSize - 1) / query.PageSize
            });
        }

        // Use case 1: жанри для випадайки фільтра каталогу
        public async Task<Result<IReadOnlyList<string>>> GetGenresAsync(CancellationToken cancellationToken = default)
        {
            var genres = await _bookRepository.GetGenresAsync(cancellationToken);

            _logger.LogInformation("Loaded {GenreCount} genre(s) for catalog filter", genres.Count);
            return Result.Success(genres);
        }

        // Use case «Переглянути популярні книги»: рейтинг книг за кількістю видач за обраний період
        public async Task<Result<IReadOnlyList<PopularBookDto>>> GetPopularBooksAsync(GetPopularBooksQuery query, CancellationToken cancellationToken = default)
        {
            var validationError = ValidatePopularBooksQuery(query);

            if (validationError is not null)
            {
                _logger.LogWarning(
                    "Popular books rejected: {ValidationError} (period {Period}, top {Top})",
                    validationError,
                    query.Period,
                    query.Top);
                return Result.Failure<IReadOnlyList<PopularBookDto>>(validationError);
            }

            _logger.LogInformation("Loading top {Top} popular books for period {Period}", query.Top, query.Period);

            var books = await _bookRepository.GetPopularAsync(GetIssuedFrom(query.Period), query.Top, cancellationToken);

            for (var index = 0; index < books.Count; index++)
            {
                books[index].Rank = index + 1;
            }

            _logger.LogInformation("Loaded {BookCount} popular book(s) for period {Period}", books.Count, query.Period);

            return Result.Success(books);
        }

        // Use case «Переглянути книги, доступні в бібліотеці»: книги, які можна взяти в обраній філії зараз,
        // з кількістю вільних примірників
        public async Task<Result<IReadOnlyList<LibraryBookDto>>> GetAvailableBooksInLibraryAsync(GetLibraryBooksQuery query, CancellationToken cancellationToken = default)
        {
            if (query.LibraryId <= 0)
            {
                const string validationError = "Оберіть бібліотеку.";
                _logger.LogWarning("Library books for {LibraryId} rejected: {ValidationError}", query.LibraryId, validationError);
                return Result.Failure<IReadOnlyList<LibraryBookDto>>(validationError);
            }

            if (!await _libraryRepository.ExistsAsync(query.LibraryId, cancellationToken))
            {
                _logger.LogWarning("Library books rejected: library {LibraryId} not found", query.LibraryId);
                return Result.Failure<IReadOnlyList<LibraryBookDto>>("Бібліотеку не знайдено.");
            }

            _logger.LogInformation("Loading books available in library {LibraryId}", query.LibraryId);

            var books = await _bookCopyRepository.GetAvailableBooksInLibraryAsync(query.LibraryId, cancellationToken);

            _logger.LogInformation(
                "Found {BookCount} book(s) with {CopyCount} available cop(ies) in library {LibraryId}",
                books.Count,
                books.Sum(book => book.AvailableCopies),
                query.LibraryId);

            return Result.Success(books);
        }

        // Use case «Переглянути схожі книги»: інші книги того ж автора або жанру, що й обрана
        public async Task<Result<IReadOnlyList<SimilarBookDto>>> GetSimilarBooksAsync(GetSimilarBooksQuery query, CancellationToken cancellationToken = default)
        {
            var validationError = ValidateSimilarBooksQuery(query);

            if (validationError is not null)
            {
                _logger.LogWarning(
                    "Similar books rejected: {ValidationError} (book {BookId}, top {Top})",
                    validationError,
                    query.BookId,
                    query.Top);
                return Result.Failure<IReadOnlyList<SimilarBookDto>>(validationError);
            }

            var book = await _bookRepository.GetByIdAsync(query.BookId, cancellationToken);

            if (book is null)
            {
                _logger.LogWarning("Similar books rejected: book {BookId} not found", query.BookId);
                return Result.Failure<IReadOnlyList<SimilarBookDto>>("Книгу не знайдено.");
            }

            _logger.LogInformation(
                "Loading top {Top} books similar to book {BookId} (author {Author}, genre {Genre})",
                query.Top,
                book.Id,
                book.Author,
                book.Genre);

            var books = await _bookRepository.GetSimilarAsync(book.Id, book.Author, book.Genre, query.Top, cancellationToken);

            _logger.LogInformation("Found {BookCount} book(s) similar to book {BookId}", books.Count, book.Id);

            return Result.Success(books);
        }

        private static string? ValidateSimilarBooksQuery(GetSimilarBooksQuery query)
        {
            if (query.BookId <= 0)
            {
                return "Оберіть книгу.";
            }

            if (query.Top < 1 || query.Top > MaxSimilarBooksTop)
            {
                return $"Кількість схожих книг має бути від 1 до {MaxSimilarBooksTop}.";
            }

            return null;
        }

        private static string? ValidatePopularBooksQuery(GetPopularBooksQuery query)
        {
            if (!Enum.IsDefined(query.Period))
            {
                return "Оберіть період.";
            }

            if (query.Top < 1 || query.Top > MaxPopularBooksTop)
            {
                return $"Кількість книг у рейтингу має бути від 1 до {MaxPopularBooksTop}.";
            }

            return null;
        }

        // Дати видачі в базі зберігаються в UTC
        private static DateTime? GetIssuedFrom(PopularBooksPeriod period)
        {
            return period switch
            {
                PopularBooksPeriod.LastMonth => DateTime.UtcNow.AddMonths(-1),
                PopularBooksPeriod.LastThreeMonths => DateTime.UtcNow.AddMonths(-3),
                PopularBooksPeriod.LastYear => DateTime.UtcNow.AddYears(-1),
                _ => null
            };
        }

        private static string? ValidateCatalogQuery(GetCatalogQuery query, string? genre, string? searchText, out int? year)
        {
            year = null;

            if (!Enum.IsDefined(query.SortBy))
            {
                return "Оберіть спосіб сортування.";
            }

            if (!Enum.IsDefined(query.SearchField))
            {
                return "Оберіть, де шукати: у назві, авторі чи описі.";
            }

            if (searchText is not null && searchText.Length > MaxCatalogSearchLength)
            {
                return $"Текст пошуку не може бути довшим за {MaxCatalogSearchLength} символів.";
            }

            if (query.LibraryId is <= 0)
            {
                return "Оберіть бібліотеку зі списку.";
            }

            if (query.PageNumber < 1 || query.PageNumber > MaxCatalogPageNumber)
            {
                return $"Номер сторінки має бути від 1 до {MaxCatalogPageNumber}.";
            }

            if (query.PageSize < 1 || query.PageSize > MaxCatalogPageSize)
            {
                return $"Кількість книг на сторінці має бути від 1 до {MaxCatalogPageSize}.";
            }

            if (genre is not null && genre.Length > MaxCatalogGenreLength)
            {
                return $"Жанр не може бути довшим за {MaxCatalogGenreLength} символів.";
            }

            var yearText = query.Year?.Trim();
            if (string.IsNullOrEmpty(yearText))
            {
                return null;
            }

            var maxYear = DateTime.Now.Year;
            if (!int.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedYear))
            {
                return "Рік має бути цілим числом, наприклад 1840.";
            }

            if (parsedYear < MinCatalogYear || parsedYear > maxYear)
            {
                return $"Рік має бути від {MinCatalogYear} до {maxYear}.";
            }

            year = parsedYear;
            return null;
        }

        private static string? ValidateSearchTitle(string searchTitle)
        {
            if (searchTitle.Length == 0)
            {
                return "Введіть назву книги для пошуку.";
            }

            if (searchTitle.Length < MinSearchTitleLength)
            {
                return $"Назва для пошуку має містити щонайменше {MinSearchTitleLength} символи.";
            }

            if (searchTitle.Length > MaxSearchTitleLength)
            {
                return $"Назва для пошуку не може бути довшою за {MaxSearchTitleLength} символів.";
            }

            return null;
        }

        private static string? ValidateSearchKeyword(string searchKeyword)
        {
            if (searchKeyword.Length == 0)
            {
                return "Введіть ключове слово для пошуку в описі.";
            }

            if (searchKeyword.Length < MinSearchKeywordLength)
            {
                return $"Ключове слово має містити щонайменше {MinSearchKeywordLength} символи.";
            }

            if (searchKeyword.Length > MaxSearchKeywordLength)
            {
                return $"Ключове слово не може бути довшим за {MaxSearchKeywordLength} символів.";
            }

            return null;
        }

        private static string? ValidateSearchAuthor(string searchAuthor)
        {
            if (searchAuthor.Length == 0)
            {
                return "Введіть ім'я або прізвище автора для пошуку.";
            }

            if (searchAuthor.Length < MinSearchAuthorLength)
            {
                return $"Ім'я автора для пошуку має містити щонайменше {MinSearchAuthorLength} символи.";
            }

            if (searchAuthor.Length > MaxSearchAuthorLength)
            {
                return $"Ім'я автора для пошуку не може бути довшим за {MaxSearchAuthorLength} символів.";
            }

            return null;
        }
    }
}
