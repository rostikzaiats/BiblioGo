
using BiblioGo.Application.Books.Dtos;
using BiblioGo.Application.Books.Queries;
using BiblioGo.Domain.Entities;

namespace BiblioGo.Application.Interfaces
{
    public interface IBookRepository
    {
        // Use case 1: одна сторінка каталогу (skip/take) з опційними фільтрами за жанром і роком та сортуванням
        Task<IReadOnlyList<Book>> GetCatalogPageAsync(
            string? genre,
            int? year,
            CatalogSortBy sortBy,
            int skip,
            int take,
            CancellationToken cancellationToken = default);

        // Use case 1: скільки книг підходить під фільтри (для кількості сторінок)
        Task<int> CountCatalogAsync(string? genre, int? year, CancellationToken cancellationToken = default);

        // Use case 1: усі жанри каталогу для випадайки фільтра, за алфавітом
        Task<IReadOnlyList<string>> GetGenresAsync(CancellationToken cancellationToken = default);

        // Use case «Популярні книги»: книги, які найчастіше видавали (з датою видачі не раніше issuedFrom, якщо вона задана),
        // від найпопулярнішої; заявки, за якими книгу ще не видали, не рахуються
        Task<IReadOnlyList<PopularBookDto>> GetPopularAsync(DateTime? issuedFrom, int top, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<SimilarBookDto>> GetSimilarAsync(int bookId, string author, string genre, int top, CancellationToken cancellationToken = default);

        // Use case 2: пошук за назвою (входження підрядка без урахування регістру)
        Task<IReadOnlyList<Book>> SearchByTitleAsync(string title, CancellationToken cancellationToken = default);

        // Use case 3: пошук за автором (входження підрядка без урахування регістру)
        Task<IReadOnlyList<Book>> SearchByAuthorAsync(string author, CancellationToken cancellationToken = default);

        // Use case «Знайти книгу за ключовим словом в описі»: книги, в описі яких є слово (без урахування регістру)
        Task<IReadOnlyList<Book>> SearchByDescriptionAsync(string keyword, CancellationToken cancellationToken = default);

        // Для випадайок: усі книги, відсортовані за назвою та автором
        Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken = default);

        // Use case 8: книга за ідентифікатором (null, якщо такої немає)
        Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        // Фонд, use case 1: чи є вже в каталозі книга з такою назвою та автором (без урахування регістру)
        Task<bool> ExistsAsync(string title, string author, CancellationToken cancellationToken = default);

        // Фонд, use case 1: додати книгу до каталогу, повертає ідентифікатор створеної книги
        Task<int> AddAsync(Book book, CancellationToken cancellationToken = default);

        // Фонд, use case 2: чи є інша книга (з іншим Id) з такою назвою та автором (без урахування регістру)
        Task<bool> ExistsAnotherAsync(string title, string author, int excludedBookId, CancellationToken cancellationToken = default);

        // Фонд, use case 2: оновити дані книги за її Id; false, якщо такої книги немає
        Task<bool> UpdateAsync(Book book, CancellationToken cancellationToken = default);

        // Фонд, use case 3: чи є по книзі активні позики (заявка Requested або видача Issued на будь-який примірник)
        Task<bool> HasActiveLoansAsync(int bookId, CancellationToken cancellationToken = default);

        // Фонд, use case 3: видалити книгу разом з її примірниками; false, якщо такої книги немає
        Task<bool> DeleteAsync(int bookId, CancellationToken cancellationToken = default);
    }
}