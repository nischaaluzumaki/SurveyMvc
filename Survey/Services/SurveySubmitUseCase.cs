using Common;
using Common.Data;
using Common.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Survey.Models;

namespace Survey.Services
{
    public class SurveySubmitUseCase : ISurveySubmitUseCase
    {
        private readonly SurveyDbContext _db;

        public SurveySubmitUseCase(SurveyDbContext db)
        {
            _db = db;
        }

        public async Task<int> ExecuteSurveyTransactionAsync(
            SurveyInsertDto surveyDto,
            List<SurveyDetailInsertDto> details)
        {
            // EnableRetryOnFailure requires all
            // transactional work to be wrapped inside
            // CreateExecutionStrategy().ExecuteAsync()
            // so the strategy can retry the entire
            // unit if a transient failure occurs.
            var strategy = _db.Database
                .CreateExecutionStrategy();

            return await strategy.ExecuteAsync(
                async () =>
                {
                    // Clear change tracker to ensure a clean state
                    // if this delegate is running as a retry attempt.
                    _db.ChangeTracker.Clear();
                    
                    // Disable automatic savepoints to prevent Npgsql ObjectDisposedException
                    // during savepoint creation inside explicit transactions.
                    _db.Database.AutoSavepointsEnabled = false;

                    await using var tx =
                        await _db.Database
                            .BeginTransactionAsync();
                    try
                    {
                        int companyId =
                            int.TryParse(
                                surveyDto.CompanyId,
                                out int parsed)
                            ? parsed
                            : 0;

                        var now = DateTime.UtcNow;

                        var survey =
                            new CustomerSurveyEntity
                            {
                                CompanyId = companyId,
                                ShopId =
                                    surveyDto.ShopId,
                                MailAddress =
                                    surveyDto
                                    .MailAddress,
                                ProcessDtm = now,
                                CheckFlg =
                                    CheckFlags.Pending,
                                DelFlg =
                                    Flags.Active,
                                RegUser =
                                    surveyDto.RegUser,
                                RegDtm = now
                            };

                        _db.CustomerSurveys.Add(survey);

                        // First save to get the
                        // generated SurveyId
                        await _db.SaveChangesAsync();

                        var detailEntities =
                            details.Select(d =>
                                new CustomerSurveyDetailEntity
                                {
                                    SurveyId =
                                        survey.SurveyId,
                                    QuestionId =
                                        d.QuestionId,
                                    QuestionSubId =
                                        d.QuestionSubId
                                        ?? string.Empty,
                                    AnswerId =
                                        d.AnswerId,
                                    Content =
                                        d.Content
                                        ?? string.Empty,
                                    Sort = d.Sort,
                                    DelFlg =
                                        Flags.Active,
                                    RegUser =
                                        d.RegUser,
                                    RegDtm = now
                                })
                            .ToList();

                        _db.CustomerSurveyDetails
                            .AddRange(detailEntities);

                        await _db.SaveChangesAsync();

                        await tx.CommitAsync();

                        return survey.SurveyId;
                    }
                    catch
                    {
                        await tx.RollbackAsync();
                        throw;
                    }
                });
        }
    }
}