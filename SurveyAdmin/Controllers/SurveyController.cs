using Common.Services;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using SurveyAdmin.Models;
using SurveyAdmin.Services;
using SurveyAdmin.ViewModels.Survey;

namespace SurveyAdmin.Controllers
{
    public class SurveyController : BaseController
    {
        private readonly ISurveyAdminSurveyUseCase _surveyUseCase;

        public SurveyController(
            ISurveyAdminSurveyUseCase surveyUseCase,
            IConfiguration config,
            ILocalizationService localization)
            : base(config, localization)
        {
            _surveyUseCase = surveyUseCase;
        }

        [HttpGet]
        public async Task<IActionResult> List(
            string shopIdFilter = "",
            string surveyFrom = "",
            string surveyTo = "",
            int currentPage = 1)
        {
            try
            {
                if (!IsCompanyAuth)
                    shopIdFilter = ShopId;

                var search = new SurveySearchDto
                {
                    CompanyId = CompanyId,
                    ShopId = shopIdFilter,
                    SurveyFrom = surveyFrom,
                    SurveyTo = surveyTo,
                    LanguageId = LanguageId
                };

                int total = await _surveyUseCase
                    .GetSurveyListCountAsync(search);
                var paging = new PagingInfo
                {
                    CurrentPage = currentPage,
                    TotalCount = total,
                    PageSize = PageSize
                };

                return View(FillBase(
                    new SurveyListViewModel
                    {
                        ShopIdFilter = shopIdFilter,
                        SurveyFrom = surveyFrom,
                        SurveyTo = surveyTo,
                        CurrentPage = currentPage,
                        Items = (await _surveyUseCase
                            .GetSurveyListAsync(
                                search,
                                paging.StartRow,
                                paging.EndRow)).Items,
                        Shops = IsCompanyAuth
                            ? await _surveyUseCase.GetShopsAsync(
                                  CompanyId, LanguageId)
                            : new List<ShopItem>(),
                        Paging = paging,
                        AlertMsg =
                            TempData["AlertMsg"]
                                as string ?? ""
                    }));
            }
            catch (Exception ex)
            {
                LogError(ex, "Survey/List");
                return ErrorView(
                    StatusCodes.Status500InternalServerError);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Detail(string surveyId)
        {
            try
            {
                if (string.IsNullOrEmpty(surveyId))
                    return RedirectToAction(nameof(List));

                var detail = await _surveyUseCase.GetSurveyDetailAsync(
                    surveyId, CompanyId, LanguageId);

                if (detail.Survey == null)
                    return RedirectToAction(nameof(List));

                return View(FillBase(
                    new SurveyDetailViewModel
                    {
                        Detail = detail
                    }));
            }
            catch (Exception ex)
            {
                LogError(ex, "Survey/Detail");
                return ErrorView(
                    StatusCodes.Status500InternalServerError);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Form(string surveyId)
        {
            try
            {
                if (string.IsNullOrEmpty(surveyId))
                    return RedirectToAction(nameof(List));

                var detail = await _surveyUseCase.GetSurveyDetailAsync(
                    surveyId, CompanyId, LanguageId);

                if (detail.Survey == null)
                    return RedirectToAction(nameof(List));

                return View(FillBase(
                    new SurveyFormViewModel
                    {
                        Detail = detail
                    }));
            }
            catch (Exception ex)
            {
                LogError(ex, "Survey/Form GET");
                return ErrorView(
                    StatusCodes.Status500InternalServerError);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Form(
            string surveyId,
            string checkFlg,
            string remark)
        {
            try
            {
                if (!string.IsNullOrEmpty(remark) &&
                    remark.Length > 100)
                {
                    var detail = await _surveyUseCase.GetSurveyDetailAsync(
                        surveyId, CompanyId, LanguageId);

                    return View(FillBase(
                        new SurveyFormViewModel
                        {
                            Detail = detail,
                            ErrorMsg = GetMessage(
                                "MSG_REMARK_MAX")
                        }));
                }

                bool ok = await _surveyUseCase.UpdateSurveyAsync(
                    new SurveyUpdateDto
                    {
                        SurveyId = surveyId,
                        CompanyId = CompanyId,
                        CheckFlg = checkFlg ?? "0",
                        Remark = remark ?? "",
                        UpdateUser = UserId
                    });

                if (!ok)
                {
                    Log.Warning(
                        "[Survey/Form POST] " +
                        "Update returned false " +
                        "— SurveyId: {SurveyId} " +
                        "User: {UserId}",
                        surveyId, UserId);
                }

                TempData["AlertMsg"] = ok
                    ? GetMessage("MSG_UPDATE_OK")
                    : GetMessage("MSG_UPDATE_FAIL");

                return RedirectToAction(nameof(List));
            }
            catch (Exception ex)
            {
                LogError(ex, "Survey/Form POST");
                return ErrorView(
                    StatusCodes.Status500InternalServerError);
            }
        }
    }
}