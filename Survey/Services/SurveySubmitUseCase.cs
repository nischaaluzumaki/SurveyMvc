using Common.Data;
using Common.Data.Entities;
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
            await using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                int companyId = int.TryParse(surveyDto.CompanyId, out int parsedCompanyId)
                    ? parsedCompanyId
                    : 0;

                var now = DateTime.UtcNow;
                var survey = new CustomerSurveyEntity
                {
                    CompanyId = companyId,
                    ShopId = surveyDto.ShopId,
                    MailAddress = surveyDto.MailAddress,
                    ProcessDtm = now,
                    CheckFlg = "0",
                    DelFlg = "0",
                    RegUser = surveyDto.RegUser,
                    RegDtm = now
                };

                _db.CustomerSurveys.Add(survey);
                await _db.SaveChangesAsync();

                var detailEntities = details.Select(d => new CustomerSurveyDetailEntity
                {
                    SurveyId = survey.SurveyId,
                    QuestionId = d.QuestionId,
                    QuestionSubId = d.QuestionSubId ?? string.Empty,
                    AnswerId = d.AnswerId,
                    Content = d.Content ?? string.Empty,
                    Sort = d.Sort,
                    DelFlg = "0",
                    RegUser = d.RegUser,
                    RegDtm = now
                });

                _db.CustomerSurveyDetails.AddRange(detailEntities);
                await _db.SaveChangesAsync();

                await tx.CommitAsync();
                return survey.SurveyId;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }
    }
}

