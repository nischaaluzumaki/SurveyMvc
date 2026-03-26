namespace Common
{
    public static class FallbackQueryHelper
    {
        public static async Task<List<T>> WithLanguageFallbackAsync<T>(
            Func<int, Task<List<T>>> query,
            int languageId)
        {
            var rows = await query(languageId);
            if (rows.Count == 0 && languageId != 1)
                rows = await query(1);
            return rows;
        }
    }
}