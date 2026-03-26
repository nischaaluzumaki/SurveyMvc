using SurveyAdmin.Models;

namespace SurveyAdmin.ViewModels.Auth
{
    public class LoginViewModel : BaseViewModel
    {
        public string LoginUserId { get; set; } = "";
        public string Password { get; set; } = "";

        public List<LanguageItem> Languages { get; set; }
            = new();
    }
}