namespace Complaint.API.Configuration;

public sealed class CustomerApiOptions
{
    public const string SectionName = "CustomerApi";

    public string BaseUrl { get; init; } = string.Empty;

    public bool IsValid =>
        Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) &&
        (string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
         string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
         uri.IsLoopback) &&
        string.IsNullOrEmpty(uri.UserInfo) &&
        string.IsNullOrEmpty(uri.Query) &&
        string.IsNullOrEmpty(uri.Fragment) &&
        uri.AbsolutePath == "/";
}
