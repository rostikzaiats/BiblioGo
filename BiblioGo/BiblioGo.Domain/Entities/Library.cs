namespace BiblioGo.Domain.Entities
{
    public class Library
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ContactInfo { get; set; } = string.Empty;

        // Адміністрування, use case 3: деактивована філія прихована з відкритого доступу
        public bool IsActive { get; set; } = true;
    }
}
