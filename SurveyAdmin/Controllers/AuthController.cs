using Common.Services;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using SurveyAdmin.Models;
using SurveyAdmin.Services;
using SurveyAdmin.ViewModels.Auth;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SurveyAdmin.Controllers
{
    public class AuthController : Controller
    {
        private readonly ISurveyAdminAuthUseCase _authUseCase;
        private readonly ILocalizationService _localization;
        private readonly IConfiguration _config;

        private const string SESSION_AUTH = "AuthUser";
        private const string SESSION_LANGUAGE = "LanguageId";

        public AuthController(
            ISurveyAdminAuthUseCase authUseCase,
            ILocalizationService localization,
            IConfiguration config)
        {
            _authUseCase = authUseCase;
            _localization = localization;
            _config = config;
        }

        [HttpGet]
        public async Task<IActionResult> Login(int lang = 1)
        {
            try
            {
                if (!string.IsNullOrEmpty(
                        HttpContext.Session
                            .GetString(SESSION_AUTH)))
                    return RedirectToAction(
                        "List", "Survey");

                return View(
                    await FillLoginBaseAsync(
                        new LoginViewModel
                        {
                            LanguageId = lang,
                            Languages = GetLanguages()
                        },
                        lang));
            }
            catch (Exception ex)
            {
                Log.Error(ex,
                    "[Auth/Login GET] Exception " +
                    "— IP: {IP}",
                    HttpContext.Connection
                        .RemoteIpAddress?.ToString()
                        ?? "");

                return View(new LoginViewModel
                {
                    LanguageId = lang,
                    Languages = GetLanguages(),
                    ErrorMsg =
                        "A system error occurred."
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel vm)
        {
            try
            {
                await FillLoginBaseAsync(vm, vm.LanguageId);
                vm.Languages = GetLanguages();

                if (string.IsNullOrEmpty(vm.LoginUserId) ||
                    string.IsNullOrEmpty(vm.Password))
                {
                    vm.ErrorMsg = vm.M("MSG_LOGIN_EMPTY");
                    return View(vm);
                }

                AuthUser user = await _authUseCase.LoginAsync(
                    vm.LoginUserId,
                    vm.Password,
                    vm.LanguageId);

                if (user == null)
                {
                    Log.Warning(
                        "[Auth/Login POST] " +
                        "Invalid credentials — " +
                        "UserId: {UserId}",
                        vm.LoginUserId);

                    vm.ErrorMsg = vm.M("MSG_LOGIN_FAIL");
                    return View(vm);
                }

                HttpContext.Session.SetString(
                    SESSION_AUTH,
                    JsonSerializer.Serialize(user));

                HttpContext.Session.SetInt32(
                    SESSION_LANGUAGE,
                    user.LanguageId);

                Log.Information(
                    "[Auth/Login POST] Login successful " +
                    "— UserId: {UserId} " +
                    "Company: {CompanyId}",
                    user.UserId,
                    user.CompanyId);

                return RedirectToAction("List", "Survey");
            }
            catch (Exception ex)
            {
                Log.Error(ex,
                    "[Auth/Login POST] Exception " +
                    "— UserId: {UserId}",
                    vm?.LoginUserId ?? "");

                await FillLoginBaseAsync(vm, vm.LanguageId);
                vm.Languages = GetLanguages();
                vm.ErrorMsg = vm.M("MSG_LOGIN_ERROR");
                return View(vm);
            }
        }

        [HttpGet]
        public IActionResult Logout()
        {
            try
            {
                string userId =
                    HttpContext.Session
                        .GetString(SESSION_AUTH)
                        is string json
                    ? JsonSerializer
                        .Deserialize<AuthUser>(json)
                        ?.UserId ?? ""
                    : "";

                HttpContext.Session.Clear();

                Log.Information(
                    "[Auth/Logout] User logged out " +
                    "— UserId: {UserId}",
                    userId);

                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                Log.Error(ex,
                    "[Auth/Logout] Exception");

                HttpContext.Session.Clear();
                return RedirectToAction("Login");
            }
        }

        // ─────────────────────────────────────────────
        // FillLoginBase — equivalent of BaseController
        // FillBase but for AuthController which cannot
        // inherit BaseController
        // ─────────────────────────────────────────────
        private async Task<LoginViewModel> FillLoginBaseAsync(
            LoginViewModel vm,
            int lang)
        {
            vm.Words = await _localization.GetWordsAsync(lang);
            vm.Messages = await _localization.GetMessagesAsync(lang);
            vm.LanguageId = lang;
            return vm;
        }

        private static string HashMd5(string input)
        {
            using var md5 = MD5.Create();
            byte[] bytes = md5.ComputeHash(
                Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(bytes)
                               .Replace("-", "")
                               .ToLower();
        }

        private List<LanguageItem> GetLanguages() =>
            Common.LanguageProvider.All
                .Select(l => new LanguageItem
                {
                    LanguageId = l.Id,
                    LanguageName = l.Name,
                    Flag = l.Flag
                })
                .ToList();
    }
}