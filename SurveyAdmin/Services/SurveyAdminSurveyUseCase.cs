using Common;
using Common.Data;
using Microsoft.EntityFrameworkCore;
using SurveyAdmin.Models;

namespace SurveyAdmin.Services
{
    public class SurveyAdminSurveyUseCase : ISurveyAdminSurveyUseCase
    {
        private readonly SurveyDbContext _db;

        public SurveyAdminSurveyUseCase(SurveyDbContext db)
        {
            _db = db;
        }

        // ─────────────────────────────────────────────
        // Count
        // ─────────────────────────────────────────────
        public Task<int> GetSurveyListCountAsync(
            SurveySearchDto search)
        {
            return BuildSurveyListQuery(search).CountAsync();
        }

        // ─────────────────────────────────────────────
        // List
        // ─────────────────────────────────────────────
        public async Task<SurveyListResult> GetSurveyListAsync(
            SurveySearchDto search,
            int startRow,
            int endRow)
        {
            int skip = Math.Max(startRow - 1, 0);
            int take = Math.Max(endRow - startRow + 1, 0);

            // BuildSurveyListQuery now projects to an
            // anonymous row that still carries the three
            // shop-name columns so we can resolve the
            // language-specific name after materialisation.
            var rows = await BuildSurveyListQuery(search)
                .OrderBy(x => x.SurveyId)
                .Skip(skip)
                .Take(take)
                .ToListAsync();

            var result = new SurveyListResult();

            foreach (var row in rows)
            {
                result.Items.Add(new SurveyListItem
                {
                    SurveyId = row.SurveyId,
                    ShopId = row.ShopId,
                    ShopName = GetShopName(
                                      search.LanguageId,
                                      row.ShopNameEng,
                                      row.ShopNameJpn,
                                      row.ShopNameNep),
                    MailAddress = row.MailAddress
                                      ?? string.Empty,
                    ProcessDtm = row.ProcessDtm?
                                      .ToString(
                                          "yyyy/MM/dd HH:mm:ss")
                                      ?? string.Empty,
                    CheckFlg = row.CheckFlg
                                      ?? CheckFlags.Pending,
                    Remark = row.Remark ?? string.Empty
                });
            }

            return result;
        }

        // ─────────────────────────────────────────────
        // Detail  — parallel query execution
        // ─────────────────────────────────────────────
        public async Task<SurveyDetailResult> GetSurveyDetailAsync(
            string surveyId,
            string companyId,
            int languageId)
        {
            var result = new SurveyDetailResult();

            if (!int.TryParse(surveyId,
                    out int parsedSurveyId) ||
                !int.TryParse(companyId,
                    out int parsedCompanyId))
            {
                return result;
            }

            // ── Header ────────────────────────────────
            // ShopId is stored as varchar — compare as
            // string, avoid Convert.ToInt32 inside LINQ.
            var header = await (
                from suv in _db.CustomerSurveys
                    .AsNoTracking()
                join shop in _db.Shops.AsNoTracking()
                    on new
                    {
                        suv.CompanyId,
                        ShopKey = suv.ShopId
                    }
                    equals new
                    {
                        shop.CompanyId,
                        ShopKey = shop.ShopId.ToString()
                    }
                    into sj
                from shop in sj.DefaultIfEmpty()
                where (suv.DelFlg ?? Flags.Active)
                          == Flags.Active
                      && suv.CompanyId == parsedCompanyId
                      && suv.SurveyId == parsedSurveyId
                select new
                {
                    suv.SurveyId,
                    suv.MailAddress,
                    suv.ProcessDtm,
                    suv.CheckFlg,
                    suv.Remark,
                    ShopNameEng = shop != null
                                      ? shop.ShopNameEng
                                      : string.Empty,
                    ShopNameJpn = shop != null
                                      ? shop.ShopNameJpn
                                      : null,
                    ShopNameNep = shop != null
                                      ? shop.ShopNameNep
                                      : null
                })
                .FirstOrDefaultAsync();

            if (header == null) return result;

            result.Survey = new SurveyDetailDto
            {
                SurveyId = header.SurveyId.ToString(),
                ShopName = GetShopName(
                                  languageId,
                                  header.ShopNameEng,
                                  header.ShopNameJpn,
                                  header.ShopNameNep),
                MailAddress = header.MailAddress
                                  ?? string.Empty,
                ProcessDtm = header.ProcessDtm?
                                  .ToString(
                                      "yyyy/MM/dd HH:mm:ss")
                                  ?? string.Empty,
                CheckFlg = header.CheckFlg
                                  ?? CheckFlags.Pending,
                Remark = header.Remark ?? string.Empty
            };

            // ── Detail rows ───────────────────────────
            var detailRows = await _db.CustomerSurveyDetails
                .AsNoTracking()
                .Where(x =>
                    (x.DelFlg ?? Flags.Active)
                    == Flags.Active &&
                    x.SurveyId == parsedSurveyId)
                .Select(x => new
                {
                    x.QuestionId,
                    x.QuestionSubId,
                    x.AnswerId,
                    x.Content
                })
                .ToListAsync();

            var questionIds = detailRows
                .Select(x => x.QuestionId)
                .Distinct()
                .ToList();

            var subQuestionIds = detailRows
                .Where(x => x.QuestionSubId
                                != string.Empty)
                .Select(x => x.QuestionId)
                .Distinct()
                .ToList();

            // ── Fire all three queries in parallel ────
            var mainQTask = QueryQuestionDetailsAsync(
                parsedSurveyId, parsedCompanyId,
                questionIds, languageId, false);

            var subQTask = QueryQuestionDetailsAsync(
                parsedSurveyId, parsedCompanyId,
                subQuestionIds, languageId, true);

            var ansTask = QueryAnswerDetailsAsync(
                parsedSurveyId, parsedCompanyId,
                languageId);

            await Task.WhenAll(mainQTask, subQTask, ansTask);

            var mainQuestions = mainQTask.Result;
            var subQuestions = subQTask.Result;
            var answers = ansTask.Result;

            // ── Language fallbacks (sequential —
            //    only executed when needed) ──────────
            if (mainQuestions.Count == 0 && languageId != 1)
                mainQuestions =
                    await QueryQuestionDetailsAsync(
                        parsedSurveyId, parsedCompanyId,
                        questionIds, 1, false);

            if (subQuestions.Count == 0 && languageId != 1)
                subQuestions =
                    await QueryQuestionDetailsAsync(
                        parsedSurveyId, parsedCompanyId,
                        subQuestionIds, 1, true);

            if (answers.Count == 0 && languageId != 1)
                answers = await QueryAnswerDetailsAsync(
                    parsedSurveyId, parsedCompanyId, 1);

            result.Questions.AddRange(mainQuestions);
            result.SubQuestions.AddRange(subQuestions);
            result.Answers.AddRange(answers);

            return result;
        }

        // ─────────────────────────────────────────────
        // Update
        // ─────────────────────────────────────────────
        public async Task<bool> UpdateSurveyAsync(
            SurveyUpdateDto dto)
        {
            if (!int.TryParse(dto.CompanyId,
                    out int companyId) ||
                !int.TryParse(dto.SurveyId,
                    out int surveyId))
            {
                return false;
            }

            var row = await _db.CustomerSurveys
                .FirstOrDefaultAsync(x =>
                    (x.DelFlg ?? Flags.Active)
                        == Flags.Active &&
                    x.CompanyId == companyId &&
                    x.SurveyId == surveyId);

            if (row == null) return false;

            row.CheckFlg = dto.CheckFlg;
            row.Remark = dto.Remark;
            row.UpdUser = dto.UpdateUser;
            row.UpdDtm = DateTime.UtcNow;

            return await _db.SaveChangesAsync() > 0;
        }

        // ─────────────────────────────────────────────
        // Shops
        // ─────────────────────────────────────────────
        public Task<List<ShopItem>> GetShopsAsync(
            string companyId,
            int languageId)
        {
            if (!int.TryParse(companyId,
                    out int parsedCompanyId))
            {
                return Task.FromResult(
                    new List<ShopItem>());
            }

            return _db.Shops
                .AsNoTracking()
                .Where(x =>
                    (x.DelFlg ?? Flags.Active)
                        == Flags.Active &&
                    x.CompanyId == parsedCompanyId)
                .OrderBy(x => x.Sort ?? 0)
                .Select(x => new ShopItem
                {
                    ShopId = x.ShopId.ToString(),
                    ShopName = GetShopName(
                                   languageId,
                                   x.ShopNameEng,
                                   x.ShopNameJpn,
                                   x.ShopNameNep)
                })
                .ToListAsync();
        }

        // ─────────────────────────────────────────────
        // Private — list query builder
        // Projects to an intermediate row type so that
        // language-specific ShopName resolution can
        // happen in C# after materialisation (EF cannot
        // translate the switch expression).
        // SurveyListRow is kept private and minimal.
        // ─────────────────────────────────────────────
        private IQueryable<SurveyListRow>
            BuildSurveyListQuery(SurveySearchDto search)
        {
            int.TryParse(
                search.CompanyId, out int companyId);

            // ShopId is varchar in the DB — join on the
            // string representation of shop.ShopId so
            // the DB can use its index without a cast.
            var query =
                from suv in _db.CustomerSurveys
                    .AsNoTracking()
                join shop in _db.Shops.AsNoTracking()
                    on new
                    {
                        suv.CompanyId,
                        ShopKey = suv.ShopId
                    }
                    equals new
                    {
                        shop.CompanyId,
                        ShopKey = shop.ShopId.ToString()
                    }
                where (suv.DelFlg ?? Flags.Active)
                          == Flags.Active &&
                      suv.CompanyId == companyId
                select new SurveyListRow
                {
                    SurveyId = suv.SurveyId,
                    ShopId = suv.ShopId,
                    ShopNameEng = shop.ShopNameEng,
                    ShopNameJpn = shop.ShopNameJpn,
                    ShopNameNep = shop.ShopNameNep,
                    MailAddress = suv.MailAddress,
                    ProcessDtm = suv.ProcessDtm,
                    CheckFlg = suv.CheckFlg,
                    Remark = suv.Remark
                };

            if (!string.IsNullOrWhiteSpace(search.ShopId))
                query = query.Where(x =>
                    x.ShopId == search.ShopId);

            if (DateTime.TryParse(
                    search.SurveyFrom, out var fromDate))
            {
                var fd = fromDate.Date;
                query = query.Where(x =>
                    x.ProcessDtm.HasValue &&
                    x.ProcessDtm.Value >= fd);
            }

            if (DateTime.TryParse(
                    search.SurveyTo, out var toDate))
            {
                var toExclusive = toDate.Date.AddDays(1);
                query = query.Where(x =>
                    x.ProcessDtm.HasValue &&
                    x.ProcessDtm.Value < toExclusive);
            }

            return query;
        }

        // ─────────────────────────────────────────────
        // Private — question detail query
        // ─────────────────────────────────────────────
        private Task<List<SurveyQuestionDetail>>
            QueryQuestionDetailsAsync(
                int surveyId,
                int companyId,
                List<int> questionIds,
                int languageId,
                bool forSubQuestion)
        {
            if (questionIds.Count == 0)
                return Task.FromResult(
                    new List<SurveyQuestionDetail>());

            return _db.SurveyQuestions
                .AsNoTracking()
                .Where(q =>
                    (q.DelFlg ?? Flags.Active)
                        == Flags.Active
                    && q.LanguageId == languageId
                    && (forSubQuestion
                            ? q.QuestionSubId
                              != string.Empty
                            : q.QuestionSubId
                              == string.Empty)
                    && questionIds.Contains(q.QuestionId)
                    && _db.CustomerSurveys.Any(suv =>
                           (suv.DelFlg ?? Flags.Active)
                               == Flags.Active
                           && suv.SurveyId == surveyId
                           && suv.CompanyId == companyId
                           && suv.ShopId == q.ShopId))
                .OrderBy(q => q.Sort ?? 0)
                .ThenBy(q => q.QuestionId)
                .ThenBy(q => q.QuestionSubId)
                .Select(q => new SurveyQuestionDetail
                {
                    QuestionId = q.QuestionId,
                    QuestionSubId = q.QuestionSubId,
                    QuestionContent = q.QuestionContent,
                    Reserve = q.Reserve
                                          ?? string.Empty,
                    Remark = q.Remark
                                          ?? string.Empty,
                    Sort = q.Sort ?? 0
                })
                .Distinct()
                .ToListAsync();
        }

        // ─────────────────────────────────────────────
        // Private — answer detail query
        // ─────────────────────────────────────────────
        private Task<List<SurveyAnswerDetail>>
            QueryAnswerDetailsAsync(
                int surveyId,
                int companyId,
                int languageId)
        {
            return (
                from suv in _db.CustomerSurveys
                    .AsNoTracking()
                join d in _db.CustomerSurveyDetails
                    .AsNoTracking()
                    on suv.SurveyId equals d.SurveyId
                join a in _db.SurveyAnswers
                    .AsNoTracking()
                    .Where(x =>
                        (x.DelFlg ?? Flags.Active)
                            == Flags.Active &&
                        x.LanguageId == languageId)
                    on new
                    {
                        d.QuestionId,
                        Aid = d.AnswerId ?? -1
                    }
                    equals new
                    {
                        a.QuestionId,
                        Aid = a.AnswerId
                    }
                    into aj
                from a in aj.DefaultIfEmpty()
                where (suv.DelFlg ?? Flags.Active)
                          == Flags.Active
                      && (d.DelFlg ?? Flags.Active)
                          == Flags.Active
                      && suv.CompanyId == companyId
                      && suv.SurveyId == surveyId
                orderby d.QuestionId,
                        d.QuestionSubId,
                        d.AnswerId
                select new SurveyAnswerDetail
                {
                    QuestionId = d.QuestionId,
                    QuestionSubId = d.QuestionSubId,
                    AnswerId = d.AnswerId,
                    Content = d.Content
                                        ?? string.Empty,
                    AnswerContent =
                        d.QuestionSubId == string.Empty
                            ? (a != null
                                   ? a.AnswerContent
                                   : string.Empty)
                            : string.Empty,
                    Answer =
                        d.QuestionSubId != string.Empty
                            ? (d.AnswerId.HasValue
                                   ? d.AnswerId.Value
                                         .ToString()
                                   : string.Empty)
                            : (a != null &&
                               !string.IsNullOrEmpty(
                                   a.AnswerContent)
                                   ? a.AnswerContent
                                   : d.Content
                                         ?? string.Empty)
                })
                .ToListAsync();
        }

        // ─────────────────────────────────────────────
        // Private — shop name resolver
        // ─────────────────────────────────────────────
        private static string GetShopName(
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

        // ─────────────────────────────────────────────
        // Private — intermediate projection type
        // Kept because EF cannot translate GetShopName
        // (a C# switch expression) inside the query
        // tree — name resolution happens after
        // materialisation in GetSurveyListAsync.
        // ─────────────────────────────────────────────
        private sealed class SurveyListRow
        {
            public int SurveyId { get; set; }
            public string ShopId { get; set; }
                = string.Empty;
            public string ShopNameEng { get; set; }
                = string.Empty;
            public string? ShopNameJpn { get; set; }
            public string? ShopNameNep { get; set; }
            public string? MailAddress { get; set; }
            public DateTime? ProcessDtm { get; set; }
            public string? CheckFlg { get; set; }
            public string? Remark { get; set; }
        }
    }
}