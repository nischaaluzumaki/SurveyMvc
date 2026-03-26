using Common;
using Common.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Serilog;
using Survey.Models;
using Survey.Services;

namespace Survey.Controllers
{
    public abstract class BaseController : Controller
    {
        protected readonly ISurveyReadUseCase _surveyReadUseCase;
        protected readonly IConfiguration _config;
        protected readonly ILocalizationService _localization;

        private const string SESSION_LANG = "LanguageId";

        protected string ShopId
        { get; private set; } = "";
        protected string CompanyId
        { get; private set; } = "";
        protected int LanguageId
        { get; private set; }
        protected ShopItem CurrentShop
        { get; private set; }

        protected Dictionary<string, string> Words
        { get; private set; } = new();
        protected Dictionary<string, string> Messages
        { get; private set; } = new();

        private static readonly HashSet<string>
            _skipActions =
                new(StringComparer.OrdinalIgnoreCase)
                {
                    "Survey/Complete",
                    "Error/Index",
                    "Home/Index"
                };

        protected BaseController(
            ISurveyReadUseCase surveyReadUseCase,
            IConfiguration config,
            ILocalizationService localization)
        {
            _surveyReadUseCase = surveyReadUseCase;
            _config = config;
            _localization = localization;
        }

        public override async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            try
            {
                string controller =
                    context.ActionDescriptor
                        .RouteValues["controller"]
                        ?? "";
                string action =
                    context.ActionDescriptor
                        .RouteValues["action"]
                        ?? "";

                string controllerAction =
                    $"{controller}/{action}";

                Log.Information(
                    "[{Controller}/{Action}] " +
                    "Request started — IP: {IP}",
                    controller.ToUpper(),
                    action.ToUpper(),
                    RequestAppContext.RemoteAddress);

                string langParam =
                    context.HttpContext
                        .Request.Query["lang"]
                        .ToString();

                if (!string.IsNullOrEmpty(langParam) &&
                    int.TryParse(
                        langParam, out int langFromUrl))
                {
                    HttpContext.Session.SetInt32(
                        SESSION_LANG, langFromUrl);
                    LanguageId = langFromUrl;
                }
                else
                {
                    int? sessionLang =
                        HttpContext.Session
                            .GetInt32(SESSION_LANG);

                    if (sessionLang.HasValue)
                    {
                        LanguageId = sessionLang.Value;
                    }
                    else
                    {
                        LanguageId = int.TryParse(
                            _config[
                                "AppSettings:LanguageId"],
                            out int def) ? def : 1;
                    }
                }

                Words = await _localization
                    .GetWordsAsync(LanguageId);
                Messages = await _localization
                    .GetMessagesAsync(LanguageId);

                if (_skipActions.Contains(
                        controllerAction))
                {
                    await next();
                    return;
                }

                string shopId =
                    context.RouteData
                        .Values["shopId"]?.ToString();

                if (string.IsNullOrWhiteSpace(shopId))
                    shopId = context.HttpContext
                        .Request.Query["shopId"]
                        .ToString();

                if (string.IsNullOrWhiteSpace(shopId) ||
                    !int.TryParse(shopId, out _))
                {
                    Log.Warning(
                        "[{Controller}/{Action}] " +
                        "ShopId missing or invalid " +
                        "— IP: {IP}",
                        controller, action,
                        RequestAppContext.RemoteAddress);

                    context.Result = RedirectToAction(
                        "Index", "Error",
                        new
                        {
                            msg = GetMessage(
                                "MSG_SHOP_NOT_FOUND")
                        });
                    return;
                }

                ShopId = shopId;
                RequestAppContext.UserId = ShopId;

                CurrentShop = await _surveyReadUseCase
                    .GetShopByIdAsync(ShopId, LanguageId);

                if (CurrentShop == null)
                {
                    Log.Warning(
                        "[{Controller}/{Action}] " +
                        "Shop not found " +
                        "— ShopId: {ShopId}",
                        controller, action, ShopId);

                    context.Result = RedirectToAction(
                        "Index", "Error",
                        new
                        {
                            msg = GetMessage(
                                "MSG_SHOP_NOT_FOUND")
                        });
                    return;
                }

                CompanyId = CurrentShop.CompanyId;

                Log.Information(
                    "[{Controller}/{Action}] " +
                    "Shop loaded " +
                    "— ShopId: {ShopId} " +
                    "CompanyId: {CompanyId} " +
                    "Lang: {Lang}",
                    controller, action,
                    ShopId, CompanyId, LanguageId);

                ViewBag.Words = Words;
                ViewBag.Messages = Messages;
                ViewBag.Lang = LanguageId;
                ViewBag.ShopId = ShopId;
                ViewBag.Languages = LanguageProvider.All;

                await next();
            }
            catch (Exception ex)
            {
                LogError(ex, "OnActionExecuting");
                context.Result = RedirectToAction(
                    "Index", "Error",
                    new
                    {
                        msg = GetMessage(
                            "MSG_SYSTEM_ERROR")
                    });
            }
        }

        // ─────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────
        protected string GetWord(
            string key,
            string fallback = "")
        {
            return Words.TryGetValue(
                key, out string val)
                ? val
                : (string.IsNullOrEmpty(fallback)
                    ? key : fallback);
        }

        protected string GetMessage(
            string key,
            string fallback = "")
        {
            return Messages.TryGetValue(
                key, out string val)
                ? val
                : (string.IsNullOrEmpty(fallback)
                    ? key : fallback);
        }

        protected void LogError(
            Exception ex,
            string context = "")
        {
            string innerMsg =
                ex.InnerException != null
                    ? $"\n│ Inner   : " +
                      $"{ex.InnerException.Message}"
                    : "";

            string stackTrace =
                FormatStackTrace(ex.StackTrace);

            Log.Error(
                "┌─── CONTROLLER ERROR " +
                "───────────────────────\n" +
                "│ Context : {Context}\n" +
                "│ User    : {UserId}\n" +
                "│ IP      : {IP}\n" +
                "│ URL     : {URL}\n" +
                "│ ShopId  : {ShopId}\n" +
                "│ Error   : {ErrorMsg}" +
                "{InnerMsg}\n" +
                "│ Stack   :\n" +
                "{StackTrace}\n" +
                "└──────────────────────────────────",
                context,
                RequestAppContext.UserId,
                RequestAppContext.RemoteAddress,
                RequestAppContext.RequestUrl,
                ShopId,
                ex.Message,
                innerMsg,
                stackTrace);
        }

        protected void LogOperation(string message)
        {
            Log.Information(
                "[Survey] {Message}" +
                " — ShopId: {ShopId}",
                message, ShopId);
        }

        private string FormatStackTrace(string stackTrace) =>
            Common.StackTraceFormatter.Format(stackTrace);
    }
}