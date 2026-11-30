using AeroUrl.Infrastructure.ShortCodes;
using Sqids;

namespace AeroUrl.UnitTests.ShortCodes
{
    public class SqidsShortCodeEncoderTests
    {
        // Test-only alphabet. It is NOT the real one (that lives in user-secrets).
        private const string TestAlphabet = "k3G7QAe51FCsPW92uEOyq4Bg6Sp8YzVTmnU0liwDdHXLajZrfxNoKIMbvhcRJt";

        private const int TestMinLength = 6;

        private static SqidsShortCodeEncoder CreateEncoder(string alphabet = TestAlphabet)
        {
            return new SqidsShortCodeEncoder(new ShortCodeOptions
            {
                Alphabet = alphabet,
                MinLength = TestMinLength
            });
        }

        // Group 1: core behavior

        [Fact]
        public void Encode_ValidId_ReturnsCodeWithMinLength()
        {
            SqidsShortCodeEncoder encoder = CreateEncoder();

            string code = encoder.Encode(1);

            Assert.True(code.Length >= TestMinLength);
        }

        [Theory]
        [InlineData(1L)]
        [InlineData(2L)]
        [InlineData(1_000L)]
        [InlineData(999_999_999L)]
        [InlineData(9_000_000_000_000L)]
        public void TryDecode_EncodedId_ReturnsSameId(long id)
        {
            SqidsShortCodeEncoder encoder = CreateEncoder();
            string code = encoder.Encode(id);

            bool success = encoder.TryDecode(code, out long decodedId);

            Assert.True(success);
            Assert.Equal(id, decodedId);
        }

        [Fact]
        public void Encode_SameIdWithTwoInstances_ReturnsSameCode()
        {
            SqidsShortCodeEncoder first = CreateEncoder();
            SqidsShortCodeEncoder second = CreateEncoder();

            Assert.Equal(first.Encode(42), second.Encode(42));
        }

        // Group 2: business rules

        [Fact]
        public void Encode_ManyIds_ProducesNoCollisions()
        {
            SqidsShortCodeEncoder encoder = CreateEncoder();
            HashSet<string> codes = new HashSet<string>();

            for (long id = 1; id <= 100_000; id++)
            {
                Assert.True(codes.Add(encoder.Encode(id)), $"Collision found at id {id}.");
            }
        }

        [Fact]
        public void Encode_ConsecutiveIds_ReturnsNonSequentialCodes()
        {
            SqidsShortCodeEncoder encoder = CreateEncoder();

            string code1 = encoder.Encode(1);
            string code2 = encoder.Encode(2);
            string code3 = encoder.Encode(3);

            Assert.NotEqual(code1, code2);
            Assert.NotEqual(code2, code3);
            Assert.NotEqual(code1[..3], code2[..3]);
            Assert.NotEqual(code2[..3], code3[..3]);
        }

        [Fact]
        public void Encode_DifferentAlphabets_ReturnsDifferentCodes()
        {
            string otherAlphabet = new string(TestAlphabet.Reverse().ToArray());
            SqidsShortCodeEncoder encoder = CreateEncoder();
            SqidsShortCodeEncoder otherEncoder = CreateEncoder(otherAlphabet);

            Assert.NotEqual(encoder.Encode(1), otherEncoder.Encode(1));
        }

        // Group 3: guards

        [Theory]
        [InlineData(0L)]
        [InlineData(-1L)]
        public void Encode_IdNotPositive_ThrowsArgumentOutOfRange(long id)
        {
            SqidsShortCodeEncoder encoder = CreateEncoder();

            Assert.Throws<ArgumentOutOfRangeException>(() => encoder.Encode(id));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_EmptyAlphabet_ThrowsInvalidOperation(string alphabet)
        {
            Assert.Throws<InvalidOperationException>(() => CreateEncoder(alphabet));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("!!!!!!")]
        public void TryDecode_InvalidCode_ReturnsFalse(string code)
        {
            SqidsShortCodeEncoder encoder = CreateEncoder();

            bool success = encoder.TryDecode(code, out long id);

            Assert.False(success);
            Assert.Equal(0, id);
        }

        [Fact]
        public void TryDecode_FakeCode_ReturnsFalse()
        {
            // Same alphabet, but without MinLength: produces a shorter code for the same id.
            SqidsEncoder<long> rawSqids = new SqidsEncoder<long>(new SqidsOptions
            {
                Alphabet = TestAlphabet
            });
            string shortCode = rawSqids.Encode(1);
            SqidsShortCodeEncoder encoder = CreateEncoder();

            bool success = encoder.TryDecode(shortCode, out long id);

            Assert.False(success);
            Assert.Equal(0, id);
        }

        [Fact]
        public void TryDecode_CodeWithManyNumbers_ReturnsFalse()
        {
            SqidsEncoder<long> rawSqids = new SqidsEncoder<long>(new SqidsOptions
            {
                Alphabet = TestAlphabet,
                MinLength = TestMinLength
            });
            string multiCode = rawSqids.Encode(1, 2);
            SqidsShortCodeEncoder encoder = CreateEncoder();

            bool success = encoder.TryDecode(multiCode, out long id);

            Assert.False(success);
            Assert.Equal(0, id);
        }
    }
}
