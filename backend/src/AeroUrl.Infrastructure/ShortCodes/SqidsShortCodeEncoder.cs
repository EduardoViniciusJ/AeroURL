using AeroUrl.Application.Abstractions.ShortCodes;

using Sqids;

namespace AeroUrl.Infrastructure.ShortCodes
{
    public class SqidsShortCodeEncoder : IShortCodeEncoder
    {
        private readonly SqidsEncoder<long> _sqids;

        public SqidsShortCodeEncoder(ShortCodeOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.Alphabet))
            {
                throw new InvalidOperationException(
                    "ShortCode:Alphabet is not configured. Set it with dotnet user-secrets.");
            }

            _sqids = new SqidsEncoder<long>(new SqidsOptions
            {
                Alphabet = options.Alphabet,
                MinLength = options.MinLength
            });
        }

        public string Encode(long id)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Id must be greater than zero.");
            }

            return _sqids.Encode(id);
        }

        public bool TryDecode(string code, out long id)
        {
            id = 0;

            if (string.IsNullOrWhiteSpace(code))
            {
                return false;
            }

            IReadOnlyList<long> numbers = _sqids.Decode(code);

            if (numbers.Count != 1)
            {
                return false;
            }

            if (_sqids.Encode(numbers[0]) != code)
            {
                return false;
            }

            id = numbers[0];
            return true;
        }
    }
}