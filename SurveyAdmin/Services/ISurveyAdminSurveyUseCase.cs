using SurveyAdmin.Models;

namespace SurveyAdmin.Services
{
    public interface ISurveyAdminSurveyUseCase
    {
        Task<int> GetSurveyListCountAsync(
            SurveySearchDto search);

        Task<SurveyListResult> GetSurveyListAsync(
            SurveySearchDto search,
            int startRow,
            int endRow);

        Task<SurveyDetailResult> GetSurveyDetailAsync(
            string surveyId,
            string companyId,
            int languageId);

        Task<bool> UpdateSurveyAsync(
            SurveyUpdateDto dto);

        Task<List<ShopItem>> GetShopsAsync(
            string companyId,
            int languageId);
    }
}
