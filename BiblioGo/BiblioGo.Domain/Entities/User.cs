using BiblioGo.Domain.Enums;

namespace BiblioGo.Domain.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public UserRole Role { get; set; }

        // Адміністрування, use case 5: філія, до фонду якої має доступ бібліотекар (null — не прив'язаний)
        public int? LibraryId { get; set; }
        public Library? Library { get; set; }
    }
}