using Common;
using Common.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Serilog;
using SurveyAdmin.Filters;
using SurveyAdmin.Models;
using SurveyAdmin.ViewModels;
using System.Text.Json;

namespace SurveyAdmin.Controllers
{
    [ServiceFilter(typeof(AuthFilter))]
    public abstract class BaseController : Controller
    {
        protected readonly IConfiguration _config;
        protected readonly ILocalizationService _localization;

        private const string SESSION_AUTH = "AuthUser";
        private const string SESSION_LANGUAGE = "LanguageId";

        protected AuthUser _auth = new();
        protected string _controllerName = "";
        protected string _actionName = "";
        protected int _languageId = 1;

        protected Dictionary<string, string> Words { get; private set; }
            = new();
        protected Dictionary<string, string> Messages { get; private set; }
            = new();

        public AuthUser CurrentUser =>
            HttpContext.Session.GetString(SESSION_AUTH)
                is string json
                ? JsonSerializer.Deserialize<AuthUser>(json)
                : null;

        protected string CompanyId =>
            _auth?.CompanyId ?? "";
        protected string ShopId =>
            _auth?.ShopId ?? "";
        protected string UserId =>
            _auth?.UserId ?? "SYSTEM";
        protected int LanguageId => _languageId;
        private int _pageSize = 20;
        protected int PageSize => _pageSize;
        protected bool IsCompanyAuth =>
            _auth?.AuthorityType == AuthorityTypes.Company;

        protected BaseController(
            IConfiguration config,
            ILocalizationService localization)
        {
            _config = config;
            _localization = localization;
        }

        // ─────────────────────────────────────────────
        // Runs BEFORE every action
        // ─────────────────────────────────────────────
        public override async Task OnActionExecutionAsync(
            ActionExecutingContext filterContext,
            ActionExecutionDelegate next)
        {
            try
            {
                _controllerName =
                    RouteData.Values["controller"]
                        ?.ToString()?.ToUpper() ?? "";
                _actionName =
                    RouteData.Values["action"]
                        ?.ToString()?.ToUpper() ?? "";

                Log.Information(
                    "[{Controller}/{Action}] " +
                    "Request started — IP: {IP}",
                    _controllerName,
                    _actionName,
                    RequestAppContext.RemoteAddress);

                string adminLangParam =
                HttpContext.Request.Query["adminLang"]
                    .ToString();

                if (!string.IsNullOrEmpty(adminLangParam) &&
                    int.TryParse(adminLangParam,
                        out int langFromUrl))
                {
                    HttpContext.Session.SetInt32(
                        SESSION_LANGUAGE, langFromUrl);
                }

                if (_controllerName == "AUTH")
                {
                    int defaultLang = int.TryParse(
                        _config["AppSettings:LanguageId"],
                        out int dl) ? dl : 1;

                    Words = await _localization
                        .GetWordsAsync(defaultLang);
                    Messages = await _localization
                        .GetMessagesAsync(defaultLang);
                    await next();
                    return;
                }

                string sessionJson =
                    HttpContext.Session
                        .GetString(SESSION_AUTH);

                if (string.IsNullOrEmpty(sessionJson))
                {
                    Log.Warning(
                        "[{Controller}/{Action}] " +
                        "Session expired — " +
                        "redirecting to login",
                        _controllerName, _actionName);

                    filterContext.Result =
                        new RedirectToActionResult(
                            "Login", "Auth", null);
                    return;
                }

                _auth = JsonSerializer
                    .Deserialize<AuthUser>(sessionJson)
                    ?? new AuthUser();

                if (!CheckAuthority())
                {
                    Log.Warning(
                        "[{Controller}/{Action}] " +
                        "Access denied — " +
                        "User: {UserId} " +
                        "AuthType: {AuthType}",
                        _controllerName, _actionName,
                        _auth.UserId,
                        _auth.AuthorityType);

                    filterContext.Result =
                        ErrorView(
                            StatusCodes.Status403Forbidden);
                    return;
                }

                _pageSize = int.TryParse(
    _config["AppSettings:PageSize"], out int ps)
    ? ps : 20;

                _languageId = ResolveLanguageId();
                RequestAppContext.UserId = _auth.UserId;

                Words = await _localization
                    .GetWordsAsync(_languageId);
                Messages = await _localization
                    .GetMessagesAsync(_languageId);

                Log.Information(
                    "[{Controller}/{Action}] Auth OK " +
                    "— User: {UserId} " +
                    "Company: {CompanyId} " +
                    "Shop: {ShopId} " +
                    "Auth: {AuthType}",
                    _controllerName, _actionName,
                    _auth.UserId,
                    _auth.CompanyId,
                    _auth.ShopId,
                    _auth.AuthorityType);

                ViewBag.Words = Words;
                ViewBag.Messages = Messages;
                ViewBag.LanguageId = _languageId;
                ViewBag.UserId = _auth?.UserId;
                ViewBag.CompanyName = _auth?.CompanyName;
                ViewBag.ShopName = _auth?.ShopName;
                ViewBag.IsCompanyAuth = IsCompanyAuth;
                ViewBag.ActionName = _actionName;
                ViewBag.ControllerName = _controllerName;
                ViewBag.ShopInfo =
                    IsCompanyAuth ||
                    string.IsNullOrEmpty(_auth?.ShopId)
                        ? _auth?.CompanyName
                        : $"{_auth?.CompanyName}" +
                          $"　{_auth?.ShopName}";
                ViewBag.ControllerNamePascal =
    RouteData.Values["controller"]?.ToString() ?? "Survey";

                await next();
            }
            catch (Exception ex)
            {
                LogError(ex, "OnActionExecuting");
                filterContext.Result =
                    ErrorView(
                        StatusCodes
                        .Status500InternalServerError);
            }
        }

        // ─────────────────────────────────────────────
        // FillBase — populates ALL BaseViewModel
        // common fields in one call.
        protected T FillBase<T>(T vm)
            where T : BaseViewModel
        {
            vm.Words = Words;
            vm.Messages = Messages;
            vm.UserId = UserId;
            vm.CompanyName = _auth?.CompanyName ?? "";
            vm.ShopName = _auth?.ShopName ?? "";
            vm.ShopId = _auth?.ShopId ?? "";
            vm.CompanyId = _auth?.CompanyId ?? "";
            vm.IsCompanyAuth = IsCompanyAuth;
            vm.LanguageId = _languageId;
            return vm;
        }

        // ─────────────────────────────────────────────
        // GetWord / GetMessage helpers
        // ─────────────────────────────────────────────
        protected string GetWord(
            string key,
            string fallback = "")
        {
            return Words.TryGetValue(key, out string val)
                ? val
                : (string.IsNullOrEmpty(fallback)
                    ? key : fallback);
        }

        protected string GetMessage(
            string key,
            string fallback = "")
        {
            return Messages.TryGetValue(key, out string val)
                ? val
                : (string.IsNullOrEmpty(fallback)
                    ? key : fallback);
        }

        protected bool CheckAuthority()
        {
            if (_controllerName == "AUTH") return true;

            if (_auth == null ||
                string.IsNullOrEmpty(_auth.UserId))
                return false;

            if (_auth.AuthorityType ==
                    AuthorityTypes.Company)
                return true;

            if (_auth.AuthorityType ==
                    AuthorityTypes.Shop)
                return _controllerName is
                    "SURVEY" or "QUESTION";

            return false;
        }

        protected int ResolveLanguageId()
        {
            int? sessionLang = HttpContext.Session
                .GetInt32(SESSION_LANGUAGE);

            if (sessionLang.HasValue)
                return sessionLang.Value;

            if (_auth?.LanguageId > 0)
                return _auth.LanguageId;

            return int.Parse(
                _config["AppSettings:LanguageId"] ?? "1");
        }

        protected IActionResult ErrorView(
            int statusCode = 500)
        {
            Response.StatusCode = statusCode;
            ViewData["statusCode"] = statusCode;

            (string title, string msg) = statusCode switch
            {
                400 => ("Bad Request",
                        "This is an invalid page request."),
                401 => ("Unauthorized",
                        "You are not authorized."),
                403 => (GetWord("AccessForbidden",
                                "Access Forbidden"),
                        GetMessage("MSG_NO_PERMISSION",
                            "You do not have permission.")),
                404 => ("Not Found",
                        "The requested page was not found."),
                503 => ("Under Maintenance",
                        "This site is under maintenance."),
                _ => (GetWord("SystemError",
                                "System Error"),
                        GetMessage("MSG_SYSTEM_ERROR",
                            "A system error has occurred."))
            };

            if (statusCode == 500)
                HttpContext.Session.Clear();

            ViewData["msg"] = msg.Replace("\n", "<br/>");
            ViewBag.Title = title;

            return View("~/Views/Shared/Error.cshtml");
        }

        protected IActionResult SystemErrorPage(
            Exception ex)
        {
            LogError(ex, "SystemError");
            return ErrorView(
                StatusCodes.Status500InternalServerError);
        }

        protected void LogError(
            Exception ex,
            string context = "")
        {
            string innerMsg = ex.InnerException != null
                ? $"\n│ Inner      : " +
                  $"{ex.InnerException.Message}"
                : "";

            string stackTrace =
                FormatStackTrace(ex.StackTrace);

            Log.Error(
                "┌─── CONTROLLER ERROR " +
                "───────────────────────\n" +
                "│ Controller : {Controller}\n" +
                "│ Action     : {Action}\n" +
                "│ Context    : {Context}\n" +
                "│ User       : {UserId}\n" +
                "│ IP         : {IP}\n" +
                "│ URL        : {URL}\n" +
                "│ Error      : {ErrorMsg}" +
                "{InnerMsg}\n" +
                "│ Stack      :\n" +
                "{StackTrace}\n" +
                "└──────────────────────────────────",
                _controllerName,
                _actionName,
                context,
                RequestAppContext.UserId,
                RequestAppContext.RemoteAddress,
                RequestAppContext.RequestUrl,
                ex.Message,
                innerMsg,
                stackTrace);
        }

        protected void LogOperation(string message)
        {
            Log.Information(
                "[{Controller}/{Action}] {Message} " +
                "— User: {UserId}",
                _controllerName,
                _actionName,
                message,
                RequestAppContext.UserId);
        }

        private string FormatStackTrace(string stackTrace) =>
            Common.StackTraceFormatter.Format(stackTrace);

        protected void SetSessionUser(AuthUser user)
        {
            HttpContext.Session.SetString(
                SESSION_AUTH,
                JsonSerializer.Serialize(user));

            HttpContext.Session.SetInt32(
                SESSION_LANGUAGE, user.LanguageId);
        }

        protected void ClearSession() =>
            HttpContext.Session.Clear();

        protected List<LanguageItem> GetLanguages() =>
     LanguageProvider.All
         .Select(l => new LanguageItem
         {
             LanguageId = l.Id,
             LanguageName = l.Name,
             Flag = l.Flag
         })
         .ToList();
    }
}