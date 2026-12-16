namespace BiblioGo.Application.Books.Queries
{
    public class GetCatalogQuery
    {
        public string? Genre { get; set; }
        public string? Year { get; set; }
        // Рядок пошуку і поле, за яким шукати (назва, автор або опис)
        public string? SearchText { get; set; }
        public CatalogSearchField SearchField { get; set; } = CatalogSearchField.Title;
        // Лише книги, примірники яких є в цій філії
        public int? LibraryId { get; set; }
        public CatalogSortBy SortBy { get; set; } = CatalogSortBy.Title;
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
