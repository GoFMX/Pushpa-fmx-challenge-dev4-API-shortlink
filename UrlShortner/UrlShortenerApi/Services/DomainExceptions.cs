namespace UrlShortenerApi.Services;

public abstract class DomainException(string message) : Exception(message)
{
    public abstract int StatusCode { get; }
    public abstract string ErrorCode { get; }
}

public sealed class InvalidUrlException(string message) : DomainException(message)
{
    public override int StatusCode => StatusCodes.Status400BadRequest;
    public override string ErrorCode => "invalid_url";
}

public sealed class InvalidAliasException(string message) : DomainException(message)
{
    public override int StatusCode => StatusCodes.Status400BadRequest;
    public override string ErrorCode => "invalid_alias";
}

public sealed class AliasConflictException(string alias)
    : DomainException($"The alias '{alias}' is already in use.")
{
    public override int StatusCode => StatusCodes.Status409Conflict;
    public override string ErrorCode => "alias_conflict";
}

public sealed class CodeGenerationFailedException()
    : DomainException("Could not generate a unique short code. Please retry.")
{
    public override int StatusCode => StatusCodes.Status503ServiceUnavailable;
    public override string ErrorCode => "code_generation_failed";
}

public sealed class ShortUrlNotFoundException(string code)
    : DomainException($"No short URL found for code '{code}'.")
{
    public override int StatusCode => StatusCodes.Status404NotFound;
    public override string ErrorCode => "not_found";
}

public sealed class ShortUrlExpiredException(string code)
    : DomainException($"The short URL '{code}' has expired.")
{
    public override int StatusCode => StatusCodes.Status410Gone;
    public override string ErrorCode => "expired";
}
