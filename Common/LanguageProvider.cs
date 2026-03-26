
namespace Common
{
    public static class LanguageProvider
    {
        public static readonly IReadOnlyList<(
            int Id, string Name, string Flag)>
            All = new[]
            {
                (1, "English",  "🇺🇸"),
                (2, "日本語",   "🇯🇵"),
                (3, "नेपाली",  "🇳🇵")
            };
    }
}