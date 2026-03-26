using Common.Services;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using SurveyAdmin.Models;
using SurveyAdmin.Services;
using SurveyAdmin.ViewModels.Question;

namespace SurveyAdmin.Controllers
{
    public class QuestionController : BaseController
    {
        private readonly ISurveyAdminQuestionUseCase _questionUseCase;
        private readonly ISurveyAdminAnswerUseCase _answerUseCase;
        private readonly ISurveyAdminSurveyUseCase _surveyUseCase;
        private readonly IQuestionValidationService _validationService;

        public QuestionController(
            ISurveyAdminQuestionUseCase questionUseCase,
            ISurveyAdminAnswerUseCase answerUseCase,
            ISurveyAdminSurveyUseCase surveyUseCase,
            IQuestionValidationService validationService,
            IConfiguration config,
            ILocalizationService localization)
            : base(config, localization)
        {
            _questionUseCase = questionUseCase;
            _answerUseCase = answerUseCase;
            _surveyUseCase = surveyUseCase;
            _validationService = validationService;
        }

        // ─────────────────────────────────────────────
        // List
        // ─────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> List(
            string selectedShopId = "")
        {
            try
            {
                var shops = IsCompanyAuth
                    ? await _surveyUseCase.GetShopsAsync(
                          CompanyId, LanguageId)
                    : new List<ShopItem>();

                if (!IsCompanyAuth)
                    selectedShopId = ShopId;
                else if (
                    string.IsNullOrEmpty(selectedShopId)
                    && shops.Any())
                    selectedShopId =
                        shops.First().ShopId;

                return View(FillBase(
                    new QuestionListViewModel
                    {
                        SelectedShopId = selectedShopId,
                        Shops = shops,
                        Questions =
                            string.IsNullOrEmpty(
                                selectedShopId)
                            ? new List<SurveyQuestion>()
                            : await _questionUseCase
                                .GetAllQuestionsAsync(
                                    selectedShopId,
                                    LanguageId),
                        AlertMsg =
                            TempData["AlertMsg"]
                                as string ?? ""
                    }));
            }
            catch (Exception ex)
            {
                LogError(ex, "Question/List");
                return ErrorView(
                    StatusCodes
                    .Status500InternalServerError);
            }
        }

        // ─────────────────────────────────────────────
        // Delete (main question)
        // ─────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            int questionId,
            string shopId,
            string questionSubId,
            int languageId)
        {
            try
            {
                if (!IsCompanyAuth &&
                    shopId != ShopId)
                    return Forbid();

                await _questionUseCase.DeleteQuestionAsync(
                    questionId, shopId,
                    questionSubId, languageId,
                    UserId);

                Log.Information(
                    "[Question/Delete] Deleted " +
                    "— QuestionId: {QuestionId} " +
                    "ShopId: {ShopId} User: {UserId}",
                    questionId, shopId, UserId);

                TempData["AlertMsg"] =
                    GetMessage("MSG_QUESTION_DELETED");

                return RedirectToAction(nameof(List),
                    new { selectedShopId = shopId });
            }
            catch (Exception ex)
            {
                LogError(ex, "Question/Delete");
                return ErrorView(
                    StatusCodes
                    .Status500InternalServerError);
            }
        }

        // ─────────────────────────────────────────────
        // Form GET
        // ─────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Form(
            int questionId = 0,
            string shopId = "",
            string editSubId = "")
        {
            try
            {
                var shops = IsCompanyAuth
                    ? await _surveyUseCase.GetShopsAsync(
                          CompanyId, LanguageId)
                    : new List<ShopItem>();

                string selectedShop = IsCompanyAuth
                    ? (string.IsNullOrEmpty(shopId)
                        ? shops.FirstOrDefault()
                              ?.ShopId ?? ""
                        : shopId)
                    : ShopId;

                var vm = FillBase(
                    new QuestionFormViewModel
                    {
                        SelectedShopId = selectedShop,
                        Shops = shops,
                        AlertMsg =
                            TempData["AlertMsg"]
                                as string ?? "",
                        ErrorField =
                            TempData["ErrorField"]
                                as string ?? ""
                    });

                if (questionId > 0)
                {
                    vm.IsNew = false;

                    var allLangs = await _questionUseCase
                        .GetQuestionAllLangsAsync(
                            questionId,
                            selectedShop, "");

                    if (!allLangs.Any())
                        return RedirectToAction(
                            nameof(List));

                    var eng = allLangs
                        .FirstOrDefault(
                            q => q.LanguageId == 1)
                        ?? allLangs.First();

                    vm.QuestionId = eng.QuestionId;
                    vm.ObjectType = eng.ObjectType;
                    vm.DigitNumber = eng.DigitNumber;
                    vm.RequiredFlg = eng.RequiredFlg;
                    vm.Reserve = eng.Reserve;
                    vm.Sort = eng.Sort;

                    vm.ContentByLang = allLangs
                        .ToDictionary(
                            q => q.LanguageId,
                            q => q.QuestionContent);

                    vm.RemarkByLang = allLangs
                        .ToDictionary(
                            q => q.LanguageId,
                            q => q.Remark);

                    vm.SubQuestions = (await _questionUseCase
                        .GetSubQuestionsAsync(
                            selectedShop, LanguageId)
                        )
                        .Where(s =>
                            s.QuestionId == questionId)
                        .OrderBy(s => s.Sort)
                        .ThenBy(s => s.QuestionSubId)
                        .ToList();

                    if (!string.IsNullOrEmpty(editSubId))
                    {
                        vm.EditingSubId = editSubId;

                        var subAllLangs =
                            await _questionUseCase
                                .GetQuestionAllLangsAsync(
                                    questionId,
                                    selectedShop,
                                    editSubId);

                        vm.SubContentByLang =
                            subAllLangs.ToDictionary(
                                q => q.LanguageId,
                                q => q.QuestionContent);

                        vm.SubSort =
                            subAllLangs
                                .FirstOrDefault()
                                ?.Sort ?? 0;
                    }
                }
                else
                {
                    vm.IsNew = true;
                    vm.QuestionId =
                        await _questionUseCase
                            .GetNextQuestionIdAsync(
                                selectedShop);
                }

                return View(vm);
            }
            catch (Exception ex)
            {
                LogError(ex, "Question/Form GET");
                return ErrorView(
                    StatusCodes
                    .Status500InternalServerError);
            }
        }

        // ─────────────────────────────────────────────
        // SaveQuestion POST
        // ─────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveQuestion(
            QuestionFormViewModel vm)
        {
            try
            {
                if (!IsCompanyAuth &&
                    vm.SelectedShopId != ShopId)
                    return Forbid();

                // ── Helper: rebuild VM for re-display
                async Task RebuildVmAsync()
                {
                    FillBase(vm);
                    vm.Shops = IsCompanyAuth
                        ? await _surveyUseCase.GetShopsAsync(
                              CompanyId, LanguageId)
                        : new List<ShopItem>();
                    vm.SubQuestions =
                        (await _questionUseCase
                            .GetSubQuestionsAsync(
                                vm.SelectedShopId,
                                LanguageId))
                            .Where(s =>
                                s.QuestionId ==
                                vm.QuestionId)
                            .ToList();
                }

                var questionError =
                    _validationService.ValidateQuestion(
                        vm,
                        key => GetMessage(key),
                        key => GetWord(key));
                if (questionError.HasError)
                {
                    await RebuildVmAsync();
                    vm.ErrorMsg = questionError.Message;
                    vm.ErrorField = questionError.Field;
                    return View("Form", vm);
                }

                if (vm.ObjectType != "3")
                {
                    vm.Reserve = "";
                    vm.RemarkByLang = new();
                }

                if (vm.ObjectType != "1" &&
                    vm.ObjectType != "2")
                    vm.DigitNumber = 0;

                await _questionUseCase.UpsertQuestionAsync(
                    new QuestionUpsertDto
                    {
                        QuestionId = vm.QuestionId,
                        ShopId = vm.SelectedShopId,
                        QuestionSubId = "",
                        ObjectType = vm.ObjectType,
                        DigitNumber = vm.DigitNumber,
                        RequiredFlg = vm.RequiredFlg,
                        Reserve = vm.Reserve ?? "",
                        Sort = vm.Sort,
                        RegUser = UserId,
                        ContentByLang = vm.ContentByLang,
                        RemarkByLang = vm.RemarkByLang
                    });

                Log.Information(
                    "[Question/SaveQuestion] {Action} " +
                    "— QuestionId: {QuestionId} " +
                    "ShopId: {ShopId} User: {UserId}",
                    vm.IsNew ? "Created" : "Updated",
                    vm.QuestionId,
                    vm.SelectedShopId,
                    UserId);

                TempData["AlertMsg"] = vm.IsNew
                    ? GetMessage("MSG_QUESTION_CREATED")
                    : GetMessage("MSG_QUESTION_UPDATED");

                bool needsSubQuestions =
                    vm.ObjectType == "3" &&
                    vm.Reserve == "2";

                bool needsAnswers =
                    (vm.ObjectType == "3" ||
                     vm.ObjectType == "4") &&
                    vm.Reserve != "2";

                if (needsSubQuestions || needsAnswers)
                    return RedirectToAction(
                        nameof(Form),
                        new
                        {
                            questionId = vm.QuestionId,
                            shopId = vm.SelectedShopId
                        });
                else
                    return RedirectToAction(
                        nameof(List),
                        new
                        {
                            selectedShopId =
                                vm.SelectedShopId
                        });
            }
            catch (Exception ex)
            {
                LogError(ex, "Question/SaveQuestion");
                return ErrorView(
                    StatusCodes
                    .Status500InternalServerError);
            }
        }

        // ─────────────────────────────────────────────
        // SaveSubQuestion POST
        // Sub question content = QUESTION_CONTENT
        // max 300 chars, English required
        // ─────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSubQuestion(
            QuestionFormViewModel vm)
        {
            try
            {
                if (!IsCompanyAuth &&
                    vm.SelectedShopId != ShopId)
                    return Forbid();

                var subQuestionError =
                    _validationService.ValidateSubQuestion(
                        vm,
                        key => GetMessage(key),
                        key => GetWord(key));
                if (subQuestionError.HasError)
                {
                    TempData["AlertMsg"] =
                        subQuestionError.Message;
                    TempData["ErrorField"] =
                        subQuestionError.Field;
                    return RedirectToAction(
                        nameof(Form),
                        new
                        {
                            questionId = vm.QuestionId,
                            shopId = vm.SelectedShopId,
                            editSubId = vm.EditingSubId
                        });
                }

                // ── Determine sub ID ───────────────────
                string subId = vm.EditingSubId;
                if (string.IsNullOrEmpty(subId))
                {
                    var existing = (await _questionUseCase
                        .GetSubQuestionsAsync(
                            vm.SelectedShopId,
                            LanguageId))
                        .Where(s =>
                            s.QuestionId ==
                            vm.QuestionId)
                        .ToList();

                    int next = existing.Any()
                        ? existing.Select(s =>
                        {
                            int.TryParse(
                                s.QuestionSubId,
                                out int n);
                            return n;
                        }).Max() + 1
                        : 1;

                    subId = next.ToString();
                }

                await _questionUseCase.UpsertQuestionAsync(
                    new QuestionUpsertDto
                    {
                        QuestionId = vm.QuestionId,
                        ShopId = vm.SelectedShopId,
                        QuestionSubId = subId,
                        ObjectType = vm.ObjectType,
                        DigitNumber = 0,
                        RequiredFlg = vm.RequiredFlg,
                        Reserve = "",
                        Sort = vm.SubSort,
                        RegUser = UserId,
                        ContentByLang =
                            vm.SubContentByLang,
                        RemarkByLang = new()
                    });

                Log.Information(
                    "[Question/SaveSubQuestion] " +
                    "Saved — QuestionId: {QuestionId}" +
                    " SubId: {SubId} User: {UserId}",
                    vm.QuestionId, subId, UserId);

                TempData["AlertMsg"] =
                    GetMessage("MSG_SUBQ_SAVED");

                return RedirectToAction(nameof(Form),
                    new
                    {
                        questionId = vm.QuestionId,
                        shopId = vm.SelectedShopId
                    });
            }
            catch (Exception ex)
            {
                LogError(ex,
                    "Question/SaveSubQuestion");
                return ErrorView(
                    StatusCodes
                    .Status500InternalServerError);
            }
        }

        // ─────────────────────────────────────────────
        // DeleteSubQuestion POST
        // ─────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSubQuestion(
            int questionId,
            string shopId,
            string questionSubId)
        {
            try
            {
                if (!IsCompanyAuth &&
                    shopId != ShopId)
                    return Forbid();

                await _questionUseCase.DeleteQuestionAsync(
                    questionId, shopId,
                    questionSubId, LanguageId, UserId);

                Log.Information(
                    "[Question/DeleteSubQuestion] " +
                    "Deleted " +
                    "— QuestionId: {QuestionId} " +
                    "SubId: {SubId} User: {UserId}",
                    questionId, questionSubId, UserId);

                TempData["AlertMsg"] =
                    GetMessage("MSG_SUBQ_DELETED");

                return RedirectToAction(nameof(Form),
                    new { questionId, shopId });
            }
            catch (Exception ex)
            {
                LogError(ex,
                    "Question/DeleteSubQuestion");
                return ErrorView(
                    StatusCodes
                    .Status500InternalServerError);
            }
        }

        // ─────────────────────────────────────────────
        // AnswerForm GET
        // ─────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> AnswerForm(
            int questionId,
            string shopId,
            int answerId = 0)
        {
            try
            {
                if (!IsCompanyAuth &&
                    shopId != ShopId)
                    return Forbid();

                var question =
                    await _questionUseCase.GetQuestionAsync(
                        questionId, shopId, "",
                        LanguageId);

                if (question == null)
                    return RedirectToAction(
                        nameof(List));

                var answers = await _answerUseCase
                    .GetAnswersByQuestionAsync(
                        questionId, LanguageId);

                var vm = FillBase(
                    new AnswerFormViewModel
                    {
                        QuestionId = questionId,
                        SelectedShopId = shopId,
                        Question = question,
                        Answers = answers,
                        AlertMsg =
                            TempData["AlertMsg"]
                                as string ?? "",
                        ErrorField =
                            TempData["ErrorField"]
                                as string ?? ""
                    });

                if (answerId > 0)
                {
                    vm.IsNew = false;

                    var allLangs = await _answerUseCase
                        .GetAnswerAllLangsAsync(
                            questionId, answerId);

                    vm.AnswerId = answerId;
                    vm.Sort =
                        allLangs.FirstOrDefault()
                            ?.Sort ?? 0;

                    vm.ContentByLang = allLangs
                        .ToDictionary(
                            a => a.LanguageId,
                            a => a.AnswerContent);

                    vm.RemarkByLang = allLangs
                        .ToDictionary(
                            a => a.LanguageId,
                            a => a.Remark);
                }
                else
                {
                    vm.IsNew = true;
                    vm.AnswerId = await _answerUseCase
                        .GetNextAnswerIdAsync(questionId);
                }

                return View(vm);
            }
            catch (Exception ex)
            {
                LogError(ex,
                    "Question/AnswerForm GET");
                return ErrorView(
                    StatusCodes
                    .Status500InternalServerError);
            }
        }

        // ─────────────────────────────────────────────
        // SaveAnswer POST
        // ─────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAnswer(
            AnswerFormViewModel vm)
        {
            try
            {
                if (!IsCompanyAuth &&
                    vm.SelectedShopId != ShopId)
                    return Forbid();

                // ── Helper: rebuild VM for re-display ─
                async Task RebuildVmAsync()
                {
                    FillBase(vm);
                    vm.Question = await _questionUseCase.GetQuestionAsync(
                            vm.QuestionId,
                            vm.SelectedShopId, "",
                            LanguageId);
                    vm.Answers =
                        await _answerUseCase
                            .GetAnswersByQuestionAsync(
                                vm.QuestionId,
                                LanguageId);
                }

                var answerError =
                    _validationService.ValidateAnswer(
                        vm,
                        key => GetMessage(key),
                        key => GetWord(key));
                if (answerError.HasError)
                {
                    await RebuildVmAsync();
                    vm.ErrorMsg = answerError.Message;
                    vm.ErrorField = answerError.Field;
                    return View("AnswerForm", vm);
                }

                await _answerUseCase.UpsertAnswerAsync(
                    new AnswerUpsertDto
                    {
                        QuestionId = vm.QuestionId,
                        AnswerId = vm.AnswerId,
                        Sort = vm.Sort,
                        RegUser = UserId,
                        ContentByLang = vm.ContentByLang,
                        RemarkByLang = vm.RemarkByLang
                    });

                Log.Information(
                    "[Question/SaveAnswer] {Action} " +
                    "— QuestionId: {QuestionId} " +
                    "AnswerId: {AnswerId} " +
                    "User: {UserId}",
                    vm.IsNew ? "Added" : "Updated",
                    vm.QuestionId,
                    vm.AnswerId,
                    UserId);

                TempData["AlertMsg"] = vm.IsNew
                    ? GetMessage("MSG_ANSWER_ADDED")
                    : GetMessage("MSG_ANSWER_UPDATED");

                return RedirectToAction(
                    nameof(AnswerForm),
                    new
                    {
                        questionId = vm.QuestionId,
                        shopId = vm.SelectedShopId
                    });
            }
            catch (Exception ex)
            {
                LogError(ex, "Question/SaveAnswer");
                return ErrorView(
                    StatusCodes
                    .Status500InternalServerError);
            }
        }

        // ─────────────────────────────────────────────
        // DeleteAnswer POST
        // ─────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAnswer(
            int questionId,
            int answerId,
            string shopId)
        {
            try
            {
                if (!IsCompanyAuth &&
                    shopId != ShopId)
                    return Forbid();

                await _answerUseCase.DeleteAnswerAsync(
                    questionId, answerId,
                    LanguageId, UserId);

                Log.Information(
                    "[Question/DeleteAnswer] Deleted " +
                    "— QuestionId: {QuestionId} " +
                    "AnswerId: {AnswerId} " +
                    "User: {UserId}",
                    questionId, answerId, UserId);

                TempData["AlertMsg"] =
                    GetMessage("MSG_ANSWER_DELETED");

                return RedirectToAction(
                    nameof(AnswerForm),
                    new { questionId, shopId });
            }
            catch (Exception ex)
            {
                LogError(ex, "Question/DeleteAnswer");
                return ErrorView(
                    StatusCodes
                    .Status500InternalServerError);
            }
        }
    }
}