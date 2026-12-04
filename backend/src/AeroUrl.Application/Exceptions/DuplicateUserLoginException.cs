namespace AeroUrl.Application.Exceptions
{
    // Thrown when two first logins of the same provider account happen at the same time.
    // The caller looks the user up again: the other request already created it.
    public class DuplicateUserLoginException : Exception
    {
        public DuplicateUserLoginException(Exception innerException)
            : base("This provider account is already linked to a user.", innerException)
        {
        }
    }
}