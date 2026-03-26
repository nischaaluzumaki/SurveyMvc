using Survey.Models;

namespace Survey.Services
{
    public interface ISurveyReadUseCase
    {
        Task<ShopItem?> GetShopByIdAsync(
            string shopId,
            int languageId);

        Task<List<SurveyQuestion>> GetQuestionsAsync(
            string shopId,
            int languageId);

        Task<List<SurveyQuestion>> GetSubQuestionsAsync(
            string shopId,
            int languageId);

        Task<List<SurveyAnswer>> GetAnswersAsync(
            string shopId,
            int languageId);

        Task<bool> SurveyExistsAsync(
            int surveyId,
            string shopId);
    }
}

