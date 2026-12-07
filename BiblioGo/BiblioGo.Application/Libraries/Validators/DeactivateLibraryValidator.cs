using BiblioGo.Application.Libraries.Commands;

namespace BiblioGo.Application.Libraries.Validators
{
    public static class DeactivateLibraryValidator
    {
        public static string? Validate(DeactivateLibraryCommand command)
        {
            return AddLibraryValidator.ValidateActorId(command.ActorId) ??
                   UpdateLibraryValidator.ValidateLibraryId(command.LibraryId);
        }
    }
}
