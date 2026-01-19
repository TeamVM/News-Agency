namespace NewsApi.Domain.Exceptions;

public class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message = "User identification required")
        : base(message)
    {
    }
}
