using Common.Services;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using Survey.Services;

namespace Survey.Controllers
{
    public class HomeController : BaseController
    {
        public HomeController(
            ISurveyReadUseCase surveyReadUseCase,
            IConfiguration config,
            ILocalizationService localization)
            : base(surveyReadUseCase, config, localization)
        {
        }

        [HttpGet]
        public IActionResult Index(string shopId = "")
        {
            try
            {
                if (string.IsNullOrEmpty(shopId))
                {
                    Log.Warning(
                        "[Home/Index] " +
                        "No shopId provided — IP: {IP}",
                        HttpContext.Connection
                            .RemoteIpAddress?
                            .ToString() ?? "");

                    return RedirectToAction(
                        "Index", "Error",
                        new
                        {
                            msg = GetMessage(
                                "MSG_SURVEY_NOT_AVAIL")
                        });
                }

                return RedirectToAction(
                    "Index", "Survey",
                    new { shopId });
            }
            catch (Exception ex)
            {
                LogError(ex, "Home/Index");

                return RedirectToAction(
                    "Index", "Error",
                    new
                    {
                        msg = GetMessage(
                            "MSG_SYSTEM_ERROR")
                    });
            }
        }
    }
}