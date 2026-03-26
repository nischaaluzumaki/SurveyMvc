using Common.Services;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using Survey.Models;
using Survey.Services;
using Survey.ViewModels;
using System.Text.Json;

namespace Survey.Controllers
{
    public class SurveyController : BaseController
    {
        private readonly ISurveySubmitUseCase
            _surveySubmitUseCase;
        private readonly ISurveyInputValidator
            _inputValidator;

        private const int MaxQuestions = 100;

        public SurveyController(
            ISurveyReadUseCase surveyReadUseCase,
            ISurveySubmitUseCase surveySubmitUseCase,
            ISurveyInputValidator inputValidator,
            IConfiguration config,
            ILocalizationService localization)
            : base(surveyReadUseCase,
                   config, localization)
        {
            _surveySubmitUseCase =
                surveySubmitUseCase;
            _inputValidator = inputValidator;
        }

        // ─────────────────────────────────────────
        // DB length constants
        // ─────────────────────────────────────────
        private const int MAX_MAIL_ADDRESS = 50;   // MAIL_ADDRESS nvarchar(50)

        private const int DEFAULT_TEXT_MAX = 1000; // safe fallback when digit=0

        // ─────────────────────────────────────────
        // GET Index
        // ─────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                var questions = await _surveyReadUseCase
                    .GetQuestionsAsync(ShopId, LanguageId);

                var subQuestions = await _surveyReadUseCase
                    .GetSubQuestionsAsync(ShopId, LanguageId);

                var answers = await _surveyReadUseCase
                    .GetAnswersAsync(ShopId, LanguageId);

                var filteredQuestions =
                    FilterQuestions(
                        questions,
                        subQuestions,
                        answers);

                if (!filteredQuestions.Any())
                {
                    Log.Warning(
                        "[Survey/Index] " +
                        "No questions configured " +
                        "— ShopId: {ShopId}",
                        ShopId);

                    return RedirectToAction(
                        "Index", "Error",
                        new
                        {
                            msg = GetMessage(
                                "MSG_NO_QUESTIONS")
                        });
                }

                var filteredSubs = subQuestions
                    .Where(s =>
                        filteredQuestions.Any(q =>
                            q.QuestionId ==
                            s.QuestionId))
                    .ToList();

                var vm = new SurveyIndexViewModel
                {
                    ShopId = ShopId,
                    ShopName = CurrentShop.ShopName,
                    LanguageId = LanguageId,
                    Questions = filteredQuestions,
                    SubQuestions = filteredSubs,
                    Answers = answers,
                    ErrorList = GetErrors(),
                    SavedForm = GetSavedForm(),
                    Words = Words,
                    Messages = Messages,
                    QuestionIdAll =
                        string.Join(",",
                            filteredQuestions
                                .Select(q =>
                                    q.QuestionId
                                     .ToString())
                                .Distinct()),
                    SubQuestionIdAll =
                        string.Join(",",
                            filteredSubs
                                .Select(s =>
                                    s.QuestionSubId
                                     .ToString())
                                .Distinct())
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                LogError(ex, "Survey/Index GET");
                return RedirectToAction(
                    "Index", "Error",
                    new
                    {
                        msg = GetMessage(
                            "MSG_SYSTEM_ERROR")
                    });
            }
        }

        // ─────────────────────────────────────────
        // POST Index
        // ─────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            IFormCollection form)
        {
            try
            {
                var qaList = BuildAnswers(
                    form, out string mail);

                // ── Email format check ─────────────
                if (!_inputValidator.IsEmailFormatValid(mail))
                {
                    Log.Warning(
                        "[Survey/Index POST] " +
                        "Invalid email " +
                        "— ShopId: {ShopId}",
                        ShopId);

                    SaveTempData(
                        new()
                        {
                            ["mail"] = GetMessage(
                                "MSG_INVALID_EMAIL")
                        },
                        mail);

                    return RedirectToAction(
                        nameof(Index),
                        new { shopId = ShopId });
                }

                // ── Email length check ─────────────
                // MAIL_ADDRESS nvarchar(50)
                if (!_inputValidator.IsEmailLengthValid(
                        mail,
                        MAX_MAIL_ADDRESS))
                {
                    Log.Warning(
                        "[Survey/Index POST] " +
                        "Email too long " +
                        "— ShopId: {ShopId}",
                        ShopId);

                    SaveTempData(
                        new()
                        {
                            ["mail"] = GetMessage(
                                "MSG_MAIL_TOO_LONG")
                        },
                        mail);

                    return RedirectToAction(
                        nameof(Index),
                        new { shopId = ShopId });
                }

                var questions = await _surveyReadUseCase
                    .GetQuestionsAsync(
                        ShopId, LanguageId);

                var subQuestions = await _surveyReadUseCase
                    .GetSubQuestionsAsync(
                        ShopId, LanguageId);

                var answers = await _surveyReadUseCase
                    .GetAnswersAsync(ShopId, LanguageId);

                var filteredQuestions =
                    FilterQuestions(
                        questions,
                        subQuestions,
                        answers);

                var filteredQaList = qaList
                    .Where(r =>
                        filteredQuestions.Any(q =>
                            q.QuestionId ==
                            r.QuestionId))
                    .ToList();

                // ── Required + digit + length ──────
                var errors = _inputValidator.ValidateAnswers(
                    filteredQaList,
                    filteredQuestions,
                    key => GetMessage(key),
                    DEFAULT_TEXT_MAX);

                if (errors.Any())
                {
                    Log.Warning(
                        "[Survey/Index POST] " +
                        "Validation failed " +
                        "— ShopId: {ShopId} " +
                        "Errors: {Count}",
                        ShopId, errors.Count);

                    SaveTempData(
                        errors, mail,
                        filteredQaList);

                    return RedirectToAction(
                        nameof(Index),
                        new { shopId = ShopId });
                }

                int surveyId =
                    await _surveySubmitUseCase
                        .ExecuteSurveyTransactionAsync(
                            new SurveyInsertDto
                            {
                                CompanyId =
                                    CompanyId,
                                ShopId =
                                    ShopId,
                                MailAddress =
                                    mail,
                                RegUser =
                                    ShopId
                            },
                            filteredQaList
                                .Select((r, i) =>
                                    new SurveyDetailInsertDto
                                    {
                                        QuestionId =
                                            r.QuestionId,
                                        QuestionSubId =
                                            r.QuestionSubId
                                            ?? "",
                                        AnswerId =
                                            r.AnswerId,
                                        Content =
                                            r.Content
                                            ?? "",
                                        Sort = i + 1,
                                        RegUser =
                                            ShopId
                                    })
                                .ToList());

                Log.Information(
                    "[Survey/Index POST] " +
                    "Survey submitted " +
                    "— ShopId: {ShopId} " +
                    "SurveyId: {SurveyId}",
                    ShopId, surveyId);

                return RedirectToAction(
                    nameof(Complete),
                    new
                    {
                        shopId = ShopId,
                        surveyId = surveyId
                    });
            }
            catch (Exception ex)
            {
                LogError(ex, "Survey/Index POST");
                return RedirectToAction(
                    "Index", "Error",
                    new
                    {
                        msg = GetMessage(
                            "MSG_SYSTEM_ERROR")
                    });
            }
        }

        // ─────────────────────────────────────────
        // Complete
        // ─────────────────────────────────────────
        public async Task<IActionResult> Complete(
            string shopId, int surveyId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(shopId)
                    || !int.TryParse(shopId, out _))
                {
                    Log.Warning(
                        "[Survey/Complete] " +
                        "Invalid shopId: {ShopId}",
                        shopId);

                    return RedirectToAction(
                        "Index", "Error");
                }

                if (!await _surveyReadUseCase.SurveyExistsAsync(
                        surveyId, shopId))
                {
                    Log.Warning(
                        "[Survey/Complete] " +
                        "Survey not found " +
                        "— ShopId: {ShopId} " +
                        "SurveyId: {SurveyId}",
                        shopId, surveyId);

                    return RedirectToAction(
                        "Index", "Error",
                        new
                        {
                            msg = GetMessage(
                                "MSG_SURVEY_NOT_FOUND")
                        });
                }

                return View(
                    new SurveyCompleteViewModel
                    {
                        ShopId = shopId,
                        SurveyId = surveyId,
                        Words = Words,
                        Messages = Messages
                    });
            }
            catch (Exception ex)
            {
                LogError(ex, "Survey/Complete");
                return RedirectToAction(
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

        private List<SurveyQuestion> FilterQuestions(
            List<SurveyQuestion> questions,
            List<SurveyQuestion> subQuestions,
            List<SurveyAnswer> answers)
        {
            return questions
                .Where(q =>
                {
                    bool isMatrix =
                        q.ObjectType == "3" &&
                        q.Reserve == "2";

                    bool isRadioOrCheckbox =
                        q.ObjectType == "3" ||
                        q.ObjectType == "4";

                    if (!isRadioOrCheckbox)
                        return true;

                    if (isMatrix)
                        return
                            !string.IsNullOrWhiteSpace(
                                q.Remark) &&
                            subQuestions.Any(s =>
                                s.QuestionId ==
                                q.QuestionId);

                    return answers.Any(a =>
                        a.QuestionId == q.QuestionId);
                })
                .ToList();
        }

        private List<QuestionAnswerRow> BuildAnswers(
            IFormCollection form,
            out string mail)
        {
            var qaList = new List<QuestionAnswerRow>();
            var questions = form["hdnQuestionIdList"]
                .ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Take(MaxQuestions)   // ← hard cap added
                .ToList();

            mail = form["answer_mail"]
                .ToString()?.Trim() ?? "";

            foreach (var qIdStr in questions)
            {
                if (!int.TryParse(
                        qIdStr, out int qId))
                    continue;

                string type =
                    form[$"hdnObjectType_{qId}"];
                string req =
                    form[$"hdnRequiredFlg_{qId}"];
                string reserve =
                    form[$"hdnReserve_{qId}"];
                int.TryParse(
                    form[$"hdnDigitNumber_{qId}"],
                    out int digit);

                if (reserve == "2")
                {
                    var subKeys = form.Keys
                        .Where(k => k.StartsWith(
                            $"answer_{qId}_"))
                        .ToList();

                    foreach (var key in subKeys)
                    {
                        string subId =
                            key.Split('_').Last();
                        qaList.Add(
                            new QuestionAnswerRow
                            {
                                QuestionId = qId,
                                QuestionSubId = subId,
                                AnswerId =
                                    TryParseInt(
                                        form[key]),
                                RequiredFlg = req,
                                ObjectType = type
                            });
                    }
                }
                else if (
                    type == ObjectTypes.Textbox ||
                    type == ObjectTypes.Textarea)
                {
                    qaList.Add(new QuestionAnswerRow
                    {
                        QuestionId = qId,
                        Content =
                            form[$"answer_{qId}"],
                        RequiredFlg = req,
                        ObjectType = type,
                        DigitNumber = digit
                    });
                }
                else
                {
                    var values =
                        form[$"answer_{qId}"]
                        .ToString()
                        .Split(',',
                            StringSplitOptions
                            .RemoveEmptyEntries);

                    if (!values.Any())
                    {
                        qaList.Add(
                            new QuestionAnswerRow
                            {
                                QuestionId = qId,
                                RequiredFlg = req,
                                ObjectType = type
                            });
                    }
                    else
                    {
                        foreach (var v in values)
                            qaList.Add(
                                new QuestionAnswerRow
                                {
                                    QuestionId = qId,
                                    AnswerId =
                                        TryParseInt(v),
                                    RequiredFlg = req,
                                    ObjectType = type
                                });
                    }
                }
            }

            return qaList;
        }

        private int? TryParseInt(string val) =>
            int.TryParse(val, out int i) ? i : null;

        private Dictionary<string, string> GetErrors()
        {
            if (TempData["SurveyErrors"]
                    is string json)
                return JsonSerializer
                    .Deserialize
                        <Dictionary<string, string>>(
                        json)
                    ?? new();
            return new();
        }

        private SavedFormData GetSavedForm()
        {
            if (TempData["SurveyForm"]
                    is string json)
                return JsonSerializer
                    .Deserialize<SavedFormData>(
                        json);
            return null;
        }

        private void SaveTempData(
            Dictionary<string, string> errors,
            string mail,
            List<QuestionAnswerRow> rows = null)
        {
            TempData["SurveyErrors"] =
                JsonSerializer.Serialize(errors);
            TempData["SurveyForm"] =
                JsonSerializer.Serialize(
                    new SavedFormData
                    {
                        Rows = rows ?? new(),
                        MailAddress = mail
                    });
        }
    }
}