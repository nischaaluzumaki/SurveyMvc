// ViewModels/Question/AnswerFormViewModel.cs
using Common;
using SurveyAdmin.Models;

namespace SurveyAdmin.ViewModels.Question
{
    public class AnswerFormViewModel : BaseViewModel
    {
        // ── Answer fields ──────────────────────────────
        public int QuestionId { get; set; }
        public int AnswerId { get; set; }
        public string SelectedShopId { get; set; } = "";
        public int Sort { get; set; }
        public Dictionary<int, string> ContentByLang
        { get; set; } = new();

        public Dictionary<int, string> RemarkByLang
        { get; set; } = new();

        public IReadOnlyList<(
            int Id, string Name, string Flag)>
            Languages => LanguageProvider.All;

        // ── Data ───────────────────────────────────────
        public SurveyQuestion Question { get; set; }
        public List<SurveyAnswer> Answers { get; set; }
            = new();

        // ── State ──────────────────────────────────────
        public bool IsNew { get; set; } = true;
        public string ErrorField { get; set; } = "";

        // ── Content helpers ────────────────────────────
        public string GetContent(int langId) =>
            ContentByLang.TryGetValue(
                langId, out var v) ? v :
            ContentByLang.TryGetValue(
                1, out var eng) ? eng : "";

        public string GetRemark(int langId) =>
            RemarkByLang.TryGetValue(
                langId, out var v) ? v :
            RemarkByLang.TryGetValue(
                1, out var eng) ? eng : "";
    }
}