using AeroUrl.Application.Abstractions.ShortCodes;

namespace AeroUrl.UnitTests.Fakes
{
    // Predictable codes ("code1", "code2"...) so tests can assert them.
    public class FakeShortCodeEncoder : IShortCodeEncoder
    {
        public string Encode(long id)
        {
            return "code" + id;
        }

        public bool TryDecode(string code, out long id)
        {
            return long.TryParse(code.Replace("code", string.Empty), out id);
        }
    }
}