namespace AeroUrl.Domain.Rules
{
    // Why a URL was refused. The Api turns each value into a clear 400 message.
    public enum UrlError
    {
        None,
        Empty,
        TooLong,
        NotAbsolute,
        UnsupportedScheme,
        HasCredentials,
        LocalAddress,
        OwnDomain
    }
}