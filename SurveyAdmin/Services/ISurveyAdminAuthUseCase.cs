using SurveyAdmin.Models;

namespace SurveyAdmin.Services
{
    public interface ISurveyAdminAuthUseCase
    {
        Task<AuthUser?> LoginAsync(
            string userId,
            string password,
            int languageId);
    }
}
