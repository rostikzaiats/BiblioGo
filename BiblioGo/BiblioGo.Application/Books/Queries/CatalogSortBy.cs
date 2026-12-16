namespace BiblioGo.Application.Books.Queries
{
    // Сортування каталогу: у UI вмикається кліком по заголовку колонки (повторний клік — у зворотному порядку)
    public enum CatalogSortBy
    {
        Title,
        Author,
        YearNewest,
        YearOldest,
        TitleDescending,
        AuthorDescending,
        Genre,
        GenreDescending
    }
}
