namespace BiblioGo.Application.Books.Queries
{
    // Перевірені фільтри каталогу, які сервіс передає в репозиторій.
    // null означає «без цього фільтра»
    public sealed record CatalogFilter(
        string? Genre,
        int? Year,
        string? SearchText,
        CatalogSearchField SearchField,
        int? LibraryId);
}
