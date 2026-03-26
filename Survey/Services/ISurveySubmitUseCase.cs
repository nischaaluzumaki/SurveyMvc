using Survey.Models;
namespace Survey.Services
{
    public interface ISurveySubmitUseCase
    {
        Task<int> ExecuteSurveyTransactionAsync(
            SurveyInsertDto surveyDto,
            List<SurveyDetailInsertDto> details);
    }
}

