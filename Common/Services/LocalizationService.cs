using Common.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Common.Services
{
    public class LocalizationService : ILocalizationService
    {
        private readonly SurveyDbContext _db;
        private readonly IMemoryCache _cache;

        // One semaphore per logical cache key is overkill;
        // a single slim lock is fine for localization loads.
        private static readonly SemaphoreSlim _lock =
            new(1, 1);

        private static readonly Func<SurveyDbContext, int,
            IEnumerable<WordProjection>>
            WordsQuery = EF.CompileQuery(
                (SurveyDbContext db, int languageId) =>
                    db.Words
                        .AsNoTracking()
                        .Where(x =>
                            (x.DelFlg ?? Flags.Active)
                            == Flags.Active &&
                            x.LanguageId == languageId)
                        .OrderBy(x => x.ItemId)
                        .Select(x => new WordProjection
                        {
                            Key = x.ItemId,
                            Value = x.Content
                        }));

        private static readonly Func<SurveyDbContext, int,
            IEnumerable<MessageProjection>>
            MessagesQuery = EF.CompileQuery(
                (SurveyDbContext db, int languageId) =>
                    db.Messages
                        .AsNoTracking()
                        .Where(x =>
                            (x.DelFlg ?? Flags.Active)
                            == Flags.Active &&
                            x.LanguageId == languageId)
                        .OrderBy(x => x.MessageId)
                        .Select(x => new MessageProjection
                        {
                            Key = x.MessageId,
                            Value = x.Content
                        }));

        public LocalizationService(
            SurveyDbContext db,
            IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public async Task<Dictionary<string, string>>
            GetWordsAsync(int languageId)
        {
            string key = $"loc:words:{languageId}";
            if (_cache.TryGetValue(key,
                    out Dictionary<string, string>? hit)
                && hit != null)
                return hit;

            await _lock.WaitAsync();
            try
            {
                // Double-check after acquiring lock
                if (_cache.TryGetValue(key,
                        out hit) && hit != null)
                    return hit;

                var result = new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);

                foreach (var row in WordsQuery(_db, languageId))
                    result.TryAdd(row.Key, row.Value);

                _cache.Set(key, result,
                    TimeSpan.FromMinutes(10));
                return result;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<Dictionary<string, string>>
            GetMessagesAsync(int languageId)
        {
            string key = $"loc:messages:{languageId}";
            if (_cache.TryGetValue(key,
                    out Dictionary<string, string>? hit)
                && hit != null)
                return hit;

            await _lock.WaitAsync();
            try
            {
                if (_cache.TryGetValue(key,
                        out hit) && hit != null)
                    return hit;

                var result = new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);

                foreach (var row in MessagesQuery(
                    _db, languageId))
                    result.TryAdd(row.Key, row.Value);

                _cache.Set(key, result,
                    TimeSpan.FromMinutes(10));
                return result;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<string> GetWordAsync(
            string itemId,
            int languageId,
            string fallback = "")
        {
            var words = await GetWordsAsync(languageId);
            return words.TryGetValue(itemId, out var val)
                ? val ?? fallback
                : fallback;
        }

        public async Task<string> GetMessageAsync(
            string messageId,
            int languageId,
            string fallback = "")
        {
            var messages = await GetMessagesAsync(languageId);
            return messages.TryGetValue(messageId, out var val)
                ? val ?? fallback
                : fallback;
        }

        private sealed class WordProjection
        {
            public string Key { get; set; } = "";
            public string Value { get; set; } = "";
        }

        private sealed class MessageProjection
        {
            public string Key { get; set; } = "";
            public string Value { get; set; } = "";
        }
    }
}