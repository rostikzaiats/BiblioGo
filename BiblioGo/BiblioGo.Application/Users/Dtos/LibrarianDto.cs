namespace BiblioGo.Application.Users.Dtos
{
    // Адміністрування, use case 5: бібліотекар і філія, до якої він прив'язаний
    public class LibrarianDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int? LibraryId { get; set; }
        public string LibraryName { get; set; } = string.Empty;

        // Текст для випадайки: «Прізвище Ім'я (email)»
        public string DisplayName => $"{FullName} ({Email})";
    }
}
