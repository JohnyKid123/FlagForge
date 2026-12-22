namespace FlagForge.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message)
        : base(message)
    {
    }
}

public sealed class ConflictException : DomainException
{
    public ConflictException(string message)
        : base(message)
    {
    }
}

public sealed class ValidationException : DomainException
{
    public ValidationException(string message)
        : base(message)
    {
        Errors = [message];
    }

    public ValidationException(IReadOnlyList<string> errors)
        : base(errors.Count == 0 ? "Validation failed." : string.Join(" ", errors))
    {
        Errors = errors;
    }

    public IReadOnlyList<string> Errors { get; }
}

public sealed class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message)
        : base(message)
    {
    }
}
