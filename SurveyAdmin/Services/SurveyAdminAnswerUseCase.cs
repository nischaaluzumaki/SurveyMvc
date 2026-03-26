using Common;
using Common.Data;
using Common.Data.Entities;
using Microsoft.EntityFrameworkCore;
using SurveyAdmin.Models;

namespace SurveyAdmin.Services
{
    public class SurveyAdminAnswerUseCase
        : ISurveyAdminAnswerUseCase
    {
        private readonly SurveyDbContext _db;

        public SurveyAdminAnswerUseCase(
            SurveyDbContext db) => _db = db;

        public Task<List<SurveyAnswer>>
            GetAnswersByQuestionAsync(
                int questionId,
                int languageId) =>
            FallbackQueryHelper.WithLanguageFallbackAsync(
                lang => QueryAnswersAsync(
                    questionId, lang),
                languageId);

        public Task<List<SurveyAnswer>>
            GetAnswerAllLangsAsync(
                int questionId,
                int answerId) =>
            _db.SurveyAnswers
                .AsNoTracking()
                .Where(x =>
                    (x.DelFlg ?? Flags.Active)
                        == Flags.Active &&
                    x.QuestionId == questionId &&
                    x.AnswerId == answerId)
                .OrderBy(x => x.LanguageId)
                .Select(x => new SurveyAnswer
                {
                    QuestionId = x.QuestionId,
                    AnswerId = x.AnswerId,
                    LanguageId = x.LanguageId,
                    AnswerContent = x.AnswerContent,
                    Remark =
                        x.Remark ?? string.Empty,
                    Sort = x.Sort ?? 0
                })
                .ToListAsync();

        public async Task<int> GetNextAnswerIdAsync(
            int questionId) =>
            await _db.Database
                .SqlQueryRaw<int>(
                    "SELECT nextval(" +
                    "'public.answer_id_seq') " +
                    "AS \"Value\"")
                .SingleAsync();

        // ─────────────────────────────────────────────
        // Upsert — explicit INSERT or UPDATE per row
        // ─────────────────────────────────────────────
        public async Task UpsertAnswerAsync(
            AnswerUpsertDto dto)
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
                    await _db.SurveyAnswers
                        .AsNoTracking()
                        .AnyAsync(x =>
                            x.QuestionId ==
                                dto.QuestionId &&
                            x.AnswerId ==
                                dto.AnswerId &&
                            x.LanguageId ==
                                lang.Id);

                if (!exists)
                {
                    // ── INSERT ────────────────────────
                    _db.SurveyAnswers.Add(
                        new SurveyAnswerEntity
                        {
                            QuestionId =
                                dto.QuestionId,
                            AnswerId =
                                dto.AnswerId,
                            LanguageId =
                                lang.Id,
                            AnswerContent =
                                finalContent,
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
                    await _db.Database
                        .ExecuteSqlRawAsync(@"
                            UPDATE public.t_survey_answer
                            SET
                                answer_content = {0},
                                remark         = {1},
                                sort           = {2},
                                upd_user       = {3},
                                upd_dtm        = {4}
                            WHERE question_id  = {5}
                              AND answer_id    = {6}
                              AND language_id  = {7}",
                            finalContent,
                            finalRemark,
                            dto.Sort,
                            dto.RegUser,
                            now,
                            dto.QuestionId,
                            dto.AnswerId,
                            lang.Id);
                }
            }
        }

        public async Task DeleteAnswerAsync(
            int questionId,
            int answerId,
            int languageId,
            string updUser)
        {
            var row = await _db.SurveyAnswers
                .FirstOrDefaultAsync(x =>
                    x.QuestionId == questionId &&
                    x.AnswerId == answerId &&
                    x.LanguageId == languageId);

            if (row != null)
            {
                row.DelFlg = Flags.Deleted;
                row.UpdUser = updUser;
                row.UpdDtm = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }
        }

        private Task<List<SurveyAnswer>>
            QueryAnswersAsync(
                int questionId,
                int languageId) =>
            _db.SurveyAnswers
                .AsNoTracking()
                .Where(x =>
                    (x.DelFlg ?? Flags.Active)
                        == Flags.Active &&
                    x.QuestionId == questionId &&
                    x.LanguageId == languageId)
                .OrderBy(x => x.Sort ?? 0)
                .ThenBy(x => x.AnswerId)
                .Select(x => new SurveyAnswer
                {
                    QuestionId = x.QuestionId,
                    AnswerId = x.AnswerId,
                    LanguageId = x.LanguageId,
                    AnswerContent = x.AnswerContent,
                    Remark =
                        x.Remark ?? string.Empty,
                    Sort = x.Sort ?? 0
                })
                .ToListAsync();
    }
}