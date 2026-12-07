using BiblioGo.Application.Libraries.Commands;

namespace BiblioGo.Application.Libraries.Validators
{
    public static class AssignLibrarianValidator
    {
        public static string? Validate(AssignLibrarianCommand command)
        {
            return AddLibraryValidator.ValidateActorId(command.ActorId) ??
                   ValidateLibrarianId(command.LibrarianId) ??
                   UpdateLibraryValidator.ValidateLibraryId(command.LibraryId);
        }

        public static string? ValidateLibrarianId(int librarianId)
        {
            return librarianId <= 0 ? "Librarian id має бути додатнім числом!" : null;
        }
    }
}
