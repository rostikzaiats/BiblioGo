namespace BiblioGo.Application.Libraries.Commands
{
    // Адміністрування, use case 5: Прив'язати бібліотекаря до філії
    public class AssignLibrarianCommand
    {
        public int ActorId { get; set; }
        public int LibrarianId { get; set; }
        public int LibraryId { get; set; }
    }
}
