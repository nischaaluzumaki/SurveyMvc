using SurveyAdmin.Models;

namespace SurveyAdmin.Services
{
    public interface ISurveyAdminQuestionUseCase
    {
        Task<List<SurveyQuestion>> GetAllQuestionsAsync(
            string shopId,
            int languageId);

        Task<List<SurveyQuestion>> GetSubQuestionsAsync(
            string shopId,
            int languageId);

        Task<SurveyQuestion?> GetQuestionAsync(
            int questionId,
            string shopId,
            string questionSubId,
            int languageId);

        Task<List<SurveyQuestion>> GetQuestionAllLangsAsync(
            int questionId,
            string shopId,
            string questionSubId);

        Task<int> GetNextQuestionIdAsync(
            string shopId);

        Task UpsertQuestionAsync(
            QuestionUpsertDto dto);

        Task DeleteQuestionAsync(
            int questionId,
            string shopId,
            string questionSubId,
            int languageId,
            string updUser);
    }
}
