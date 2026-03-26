using Common.Services;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using Survey.Services;

namespace Survey.Controllers
{
    public class ErrorController : BaseController
    {
        public ErrorController(
            ISurveyReadUseCase surveyReadUseCase,
            IConfiguration config,
            ILocalizationService localization)
            : base(surveyReadUseCase, config, localization)
        {
        }

        [HttpGet]
        public IActionResult Index(string msg = "")
        {
            try
            {
                if (string.IsNullOrWhiteSpace(msg))
                {
                    msg = GetMessage(
                        "MSG_SURVEY_NOT_AVAIL");
                }

                Log.Warning(
                    "[Error/Index] Error page shown " +
                    "— Message: {Message} IP: {IP}",
                    msg,
                    HttpContext.Connection
                        .RemoteIpAddress?
                        .ToString() ?? "");

                ViewBag.Message = msg;
                return View();
            }
            catch (Exception ex)
            {
                LogError(ex, "Error/Index");

                ViewBag.Message =
                    GetMessage("MSG_SYSTEM_ERROR");
                return View();
            }
        }
    }
}