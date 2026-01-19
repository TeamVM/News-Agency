namespace NewsApi.Domain.Exceptions;

public class LockConflictException : DomainException
{
    public LockConflictException(string lockedBy)
        : base("News is currently locked by another user")
    {
        LockedBy = lockedBy;
    }

    public string LockedBy { get; }
}
