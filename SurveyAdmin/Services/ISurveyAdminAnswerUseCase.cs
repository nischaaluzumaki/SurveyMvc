using SurveyAdmin.Models;

namespace SurveyAdmin.Services
{
    public interface ISurveyAdminAnswerUseCase
    {
        Task<List<SurveyAnswer>> GetAnswersByQuestionAsync(
            int questionId,
            int languageId);

        Task<List<SurveyAnswer>> GetAnswerAllLangsAsync(
            int questionId,
            int answerId);

        Task<int> GetNextAnswerIdAsync(
            int questionId);

        Task UpsertAnswerAsync(
            AnswerUpsertDto dto);

        Task DeleteAnswerAsync(
            int questionId,
            int answerId,
            int languageId,
            string updUser);
    }
}
