namespace AeroUrl.Infrastructure.ShortCodes
{
    public class ShortCodeOptions
    {
        public const string SectionName = "ShortCode";
        public string Alphabet { get; set; } = string.Empty;
        public int MinLength { get; set; }
    }
}
