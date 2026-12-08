namespace TentacleOracle.Extensions;

public static class WebUrlHelper
{
    public static string? Normalize(string? value)
    {
        var candidate = value?.Trim();
        if (string.IsNullOrWhiteSpace(candidate)) return null;

        if (candidate.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || candidate.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return Uri.TryCreate(candidate, UriKind.Absolute, out var absoluteUri)
                   && (absoluteUri.Scheme == Uri.UriSchemeHttp || absoluteUri.Scheme == Uri.UriSchemeHttps)
                   && !string.IsNullOrWhiteSpace(absoluteUri.Host)
                   && string.IsNullOrEmpty(absoluteUri.UserInfo)
                ? absoluteUri.AbsoluteUri
                : null;
        }

        if (candidate.Contains("://", StringComparison.Ordinal)) return null;

        var httpsUrl = $"https://{candidate}";
        return Uri.TryCreate(httpsUrl, UriKind.Absolute, out var httpsUri)
               && httpsUri.Scheme == Uri.UriSchemeHttps
               && !string.IsNullOrWhiteSpace(httpsUri.Host)
               && string.IsNullOrEmpty(httpsUri.UserInfo)
            ? httpsUri.AbsoluteUri
            : null;
    }
}