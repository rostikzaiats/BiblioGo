namespace BiblioGo.Application.Books.Dtos
{
    // Рядок таблиці каталогу: книга і філії, де є її примірники (крім списаних)
    public class CatalogBookDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public int Year { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Libraries { get; set; } = string.Empty;
    }
}
