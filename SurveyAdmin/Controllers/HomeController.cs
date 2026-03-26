using Common.Services;
using Microsoft.AspNetCore.Mvc;

namespace SurveyAdmin.Controllers
{
    public class HomeController : BaseController
    {
        public HomeController(
            IConfiguration config,
            ILocalizationService localization)
            : base(config, localization) { }

        public IActionResult Index()
        {
            return RedirectToAction("Login", "Auth");
        }
    }
}