namespace UrlShortenerApi.Services;

public interface IShortCodeGenerator
{
    /// <summary>Generates a random short code of the configured length.</summary>
    string Generate(int length);
}
