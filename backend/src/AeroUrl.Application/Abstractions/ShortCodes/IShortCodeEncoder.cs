namespace AeroUrl.Application.Abstractions.ShortCodes
{
    public interface IShortCodeEncoder
    {
        string Encode(long id);

        bool TryDecode(string code, out long id);
    }
}