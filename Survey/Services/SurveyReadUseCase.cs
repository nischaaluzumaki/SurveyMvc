using Common;
using Common.Data;
using Survey.Models;
using Microsoft.EntityFrameworkCore;

namespace Survey.Services
{
    public class SurveyReadUseCase : ISurveyReadUseCase
    {
        private readonly SurveyDbContext _db;

        public SurveyReadUseCase(SurveyDbContext db)
            => _db = db;

        public async Task<ShopItem?> GetShopByIdAsync(
            string shopId, int languageId)
        {
            if (!int.TryParse(shopId, out int id))
                return null;

            var row = await _db.Shops
                .AsNoTracking()
                .Where(x =>
                    (x.DelFlg ?? Flags.Active)
                    == Flags.Active &&
                    x.ShopId == id)
                .Select(x => new
                {
                    x.ShopId,
                    x.CompanyId,
                    x.ShopNameEng,
                    x.ShopNameJpn,
                    x.ShopNameNep
                })
                .FirstOrDefaultAsync();

            if (row == null) return null;

            return new ShopItem
            {
                ShopId = row.ShopId.ToString(),
                CompanyId = row.CompanyId.ToString(),
                ShopName = ResolveShopName(
                    languageId,
                    row.ShopNameEng,
                    row.ShopNameJpn,
                    row.ShopNameNep)
            };
        }

        public Task<List<SurveyQuestion>> GetQuestionsAsync(
            string shopId, int languageId) =>
            FallbackQueryHelper.WithLanguageFallbackAsync(
                lang => QueryQuestionsAsync(
                    shopId, lang, false),
                languageId);

        public Task<List<SurveyQuestion>> GetSubQuestionsAsync(
            string shopId, int languageId) =>
            FallbackQueryHelper.WithLanguageFallbackAsync(
                lang => QueryQuestionsAsync(
                    shopId, lang, true),
                languageId);

        public Task<List<SurveyAnswer>> GetAnswersAsync(
            string shopId, int languageId) =>
            FallbackQueryHelper.WithLanguageFallbackAsync(
                lang => QueryAnswersAsync(shopId, lang),
                languageId);

        public Task<bool> SurveyExistsAsync(
            int surveyId, string shopId) =>
            _db.CustomerSurveys
                .AsNoTracking()
                .AnyAsync(x =>
                    x.SurveyId == surveyId &&
                    x.ShopId == shopId &&
                    (x.DelFlg ?? Flags.Active)
                    == Flags.Active);

        // ── private helpers ─────────────────────────

        private static string ResolveShopName(
            int languageId,
            string eng,
            string? jpn,
            string? nep) =>
            languageId switch
            {
                2 => string.IsNullOrWhiteSpace(jpn)
                        ? eng : jpn,
                3 => string.IsNullOrWhiteSpace(nep)
                        ? eng : nep,
                _ => eng
            };

        private Task<List<SurveyQuestion>>
            QueryQuestionsAsync(
                string shopId,
                int languageId,
                bool includeSubs)
        {
            var q = _db.SurveyQuestions
                .AsNoTracking()
                .Where(x =>
                    (x.DelFlg ?? Flags.Active)
                    == Flags.Active &&
                    x.ShopId == shopId &&
                    x.LanguageId == languageId);

            q = includeSubs
                ? q.Where(x => x.QuestionSubId != "")
                : q.Where(x => x.QuestionSubId == "");

            return q
                .OrderBy(x => x.Sort ?? 0)
                .ThenBy(x => x.QuestionId)
                .ThenBy(x => x.QuestionSubId)
                .Select(x => new SurveyQuestion
                {
                    QuestionId = x.QuestionId,
                    ShopId = x.ShopId,
                    QuestionSubId = x.QuestionSubId,
                    LanguageId = x.LanguageId,
                    QuestionContent = x.QuestionContent,
                    ObjectType = x.ObjectType,
                    DigitNumber = x.DigitNumber ?? 0,
                    RequiredFlg = x.RequiredFlg
                                      ?? RequiredFlags.Optional,
                    Reserve = x.Reserve
                                      ?? string.Empty,
                    Remark = x.Remark
                                      ?? string.Empty,
                    Sort = x.Sort ?? 0
                })
                .ToListAsync();
        }

        private Task<List<SurveyAnswer>> QueryAnswersAsync(
            string shopId, int languageId) =>
            (from a in _db.SurveyAnswers.AsNoTracking()
             join q in _db.SurveyQuestions.AsNoTracking()
                 on new { a.QuestionId, a.LanguageId }
                 equals new { q.QuestionId, q.LanguageId }
             where (a.DelFlg ?? Flags.Active) == Flags.Active
                && (q.DelFlg ?? Flags.Active) == Flags.Active
                && q.ShopId == shopId
                && a.LanguageId == languageId
             orderby a.QuestionId, (a.Sort ?? 0)
             select new SurveyAnswer
             {
                 QuestionId = a.QuestionId,
                 AnswerId = a.AnswerId,
                 LanguageId = a.LanguageId,
                 AnswerContent = a.AnswerContent,
                 Sort = a.Sort ?? 0
             })
            .ToListAsync();
    }
}