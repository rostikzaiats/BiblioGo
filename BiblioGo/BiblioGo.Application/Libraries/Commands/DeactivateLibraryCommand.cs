namespace BiblioGo.Application.Libraries.Commands
{
    // Адміністрування, use case 3: Видалити / деактивувати філію
    public class DeactivateLibraryCommand
    {
        public int ActorId { get; set; }
        public int LibraryId { get; set; }
    }
}
