using Common;
using Common.Data;
using Common.Data.Entities;
using Microsoft.EntityFrameworkCore;
using SurveyAdmin.Models;

namespace SurveyAdmin.Services
{
    public class SurveyAdminQuestionUseCase
        : ISurveyAdminQuestionUseCase
    {
        private readonly SurveyDbContext _db;

        public SurveyAdminQuestionUseCase(
            SurveyDbContext db) => _db = db;

        public Task<List<SurveyQuestion>>
            GetAllQuestionsAsync(
                string shopId,
                int languageId) =>
            FallbackQueryHelper.WithLanguageFallbackAsync(
                lang => QueryByShopAsync(
                    shopId, lang, null),
                languageId);

        public Task<List<SurveyQuestion>>
            GetSubQuestionsAsync(
                string shopId,
                int languageId) =>
            FallbackQueryHelper.WithLanguageFallbackAsync(
                lang => QueryByShopAsync(
                    shopId, lang, true),
                languageId);

        public async Task<SurveyQuestion?>
            GetQuestionAsync(
                int questionId,
                string shopId,
                string questionSubId,
                int languageId)
        {
            var row = await QuerySingleAsync(
                questionId, shopId,
                questionSubId, languageId);

            if (row == null && languageId != 1)
                row = await QuerySingleAsync(
                    questionId, shopId,
                    questionSubId, 1);

            return row;
        }

        public Task<List<SurveyQuestion>>
            GetQuestionAllLangsAsync(
                int questionId,
                string shopId,
                string questionSubId) =>
            _db.SurveyQuestions
                .AsNoTracking()
                .Where(x =>
                    (x.DelFlg ?? Flags.Active)
                        == Flags.Active
                    && x.QuestionId == questionId
                    && x.ShopId == shopId
                    && x.QuestionSubId == questionSubId)
                .OrderBy(x => x.LanguageId)
                .Select(MapQuestionExpression)
                .ToListAsync();

        public async Task<int> GetNextQuestionIdAsync(
            string shopId) =>
            await _db.Database
                .SqlQueryRaw<int>(
                    "SELECT nextval(" +
                    "'public.question_id_seq') " +
                    "AS \"Value\"")
                .SingleAsync();

        // ─────────────────────────────────────────────
        // Upsert — explicit INSERT or UPDATE per row
        // No change tracker collision possible because
        // we never load tracked entities and then Add
        // new ones with the same key.
        // ─────────────────────────────────────────────
        public async Task UpsertQuestionAsync(
            QuestionUpsertDto dto)
        {
            dto.ContentByLang.TryGetValue(
                1, out string? engContent);
            dto.RemarkByLang.TryGetValue(
                1, out string? engRemark);

            var now = DateTime.UtcNow;

            foreach (var lang in LanguageProvider.All)
            {
                dto.ContentByLang.TryGetValue(
                    lang.Id, out string? content);
                dto.RemarkByLang.TryGetValue(
                    lang.Id, out string? remark);

                if (lang.Id != 1 &&
                    string.IsNullOrWhiteSpace(content))
                    continue;

                string finalContent =
                    string.IsNullOrWhiteSpace(content)
                        ? engContent ?? ""
                        : content;

                string finalRemark =
                    string.IsNullOrWhiteSpace(remark)
                        ? engRemark ?? ""
                        : remark;

                // Check existence with AsNoTracking —
                // never load into the change tracker
                bool exists =
                    await _db.SurveyQuestions
                        .AsNoTracking()
                        .AnyAsync(x =>
                            x.QuestionId ==
                                dto.QuestionId
                            && x.ShopId ==
                                dto.ShopId
                            && x.QuestionSubId ==
                                dto.QuestionSubId
                            && x.LanguageId ==
                                lang.Id);

                if (!exists)
                {
                    // ── INSERT ────────────────────────
                    _db.SurveyQuestions.Add(
                        new SurveyQuestionEntity
                        {
                            QuestionId =
                                dto.QuestionId,
                            ShopId =
                                dto.ShopId,
                            QuestionSubId =
                                dto.QuestionSubId,
                            LanguageId =
                                lang.Id,
                            QuestionContent =
                                finalContent,
                            ObjectType =
                                dto.ObjectType,
                            DigitNumber =
                                dto.DigitNumber,
                            RequiredFlg =
                                dto.RequiredFlg,
                            Reserve =
                                dto.Reserve ?? "",
                            Remark =
                                finalRemark,
                            Sort =
                                dto.Sort,
                            DelFlg =
                                Flags.Active,
                            RegUser =
                                dto.RegUser,
                            RegDtm = now
                        });

                    await _db.SaveChangesAsync();
                }
                else
                {
                    // ── UPDATE via raw SQL ─────────────
                    // ExecuteSqlRawAsync bypasses the
                    // change tracker entirely — no
                    // collision possible, no stale
                    // entity state issues.
                    await _db.Database
                        .ExecuteSqlRawAsync(@"
                            UPDATE public.t_survey_question
                            SET
                                question_content = {0},
                                object_type      = {1},
                                digit_number     = {2},
                                required_flg     = {3},
                                reserve          = {4},
                                remark           = {5},
                                sort             = {6},
                                upd_user         = {7},
                                upd_dtm          = {8}
                            WHERE question_id     = {9}
                              AND shop_id         = {10}
                              AND question_sub_id = {11}
                              AND language_id     = {12}",
                            finalContent,
                            dto.ObjectType,
                            dto.DigitNumber,
                            dto.RequiredFlg,
                            dto.Reserve ?? "",
                            finalRemark,
                            dto.Sort,
                            dto.RegUser,
                            now,
                            dto.QuestionId,
                            dto.ShopId,
                            dto.QuestionSubId,
                            lang.Id);
                }
            }
        }

        // ─────────────────────────────────────────────
        // Delete — materialise before iterating
        // ─────────────────────────────────────────────
        public async Task DeleteQuestionAsync(
            int questionId,
            string shopId,
            string questionSubId,
            int languageId,
            string updUser)
        {
            var query = _db.SurveyQuestions
                .Where(x =>
                    x.QuestionId == questionId
                    && x.ShopId == shopId
                    && x.LanguageId == languageId);

            if (!string.IsNullOrEmpty(questionSubId))
                query = query.Where(x =>
                    x.QuestionSubId == questionSubId);

            var rows = await query.ToListAsync();
            var now = DateTime.UtcNow;

            foreach (var row in rows)
            {
                row.DelFlg = Flags.Deleted;
                row.UpdUser = updUser;
                row.UpdDtm = now;
            }

            await _db.SaveChangesAsync();
        }

        // ─────────────────────────────────────────────
        // Private queries
        // ─────────────────────────────────────────────
        private Task<List<SurveyQuestion>>
            QueryByShopAsync(
                string shopId,
                int languageId,
                bool? includeSubs)
        {
            var query = _db.SurveyQuestions
                .AsNoTracking()
                .Where(x =>
                    (x.DelFlg ?? Flags.Active)
                        == Flags.Active &&
                    x.ShopId == shopId &&
                    x.LanguageId == languageId);

            if (includeSubs == true)
                query = query.Where(x =>
                    x.QuestionSubId != string.Empty);
            else if (includeSubs == false)
                query = query.Where(x =>
                    x.QuestionSubId == string.Empty);

            return query
                .OrderBy(x => x.Sort ?? 0)
                .ThenBy(x => x.QuestionId)
                .ThenBy(x => x.QuestionSubId)
                .Select(MapQuestionExpression)
                .ToListAsync();
        }

        private Task<SurveyQuestion?>
            QuerySingleAsync(
                int questionId,
                string shopId,
                string questionSubId,
                int languageId) =>
            _db.SurveyQuestions
                .AsNoTracking()
                .Where(x =>
                    (x.DelFlg ?? Flags.Active)
                        == Flags.Active
                    && x.QuestionId == questionId
                    && x.ShopId == shopId
                    && x.QuestionSubId == questionSubId
                    && x.LanguageId == languageId)
                .Select(MapQuestionExpression)
                .FirstOrDefaultAsync();

        private static readonly
            System.Linq.Expressions.Expression
                <Func<SurveyQuestionEntity,
                    SurveyQuestion>>
            MapQuestionExpression = x =>
                new SurveyQuestion
                {
                    QuestionId = x.QuestionId,
                    ShopId = x.ShopId,
                    QuestionSubId = x.QuestionSubId,
                    LanguageId = x.LanguageId,
                    QuestionContent =
                        x.QuestionContent,
                    ObjectType = x.ObjectType,
                    DigitNumber =
                        x.DigitNumber ?? 0,
                    RequiredFlg =
                        x.RequiredFlg
                        ?? RequiredFlags.Optional,
                    Reserve =
                        x.Reserve ?? string.Empty,
                    Remark =
                        x.Remark ?? string.Empty,
                    Sort = x.Sort ?? 0
                };
    }
}