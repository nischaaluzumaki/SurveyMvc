// ViewModels/Question/QuestionFormViewModel.cs
using Common;
using SurveyAdmin.Models;

namespace SurveyAdmin.ViewModels.Question
{
    public class QuestionFormViewModel : BaseViewModel
    {
        // ── Question fields ────────────────────────────
        public int QuestionId { get; set; }
        public string SelectedShopId { get; set; } = "";
        public string ObjectType { get; set; } = "1";
        public int DigitNumber { get; set; }
        public string RequiredFlg { get; set; } = "0";
        public string Reserve { get; set; } = "";
        public int Sort { get; set; }
        public Dictionary<int, string> ContentByLang
        { get; set; } = new();

        public Dictionary<int, string> RemarkByLang
        { get; set; } = new();

        public Dictionary<int, string> SubContentByLang
        { get; set; } = new();
        public int SubSort { get; set; }
        public string EditingSubId { get; set; } = "";

        public IReadOnlyList<(
            int Id, string Name, string Flag)>
            Languages => LanguageProvider.All;

        // ── Data ───────────────────────────────────────
        public List<ShopItem> Shops
        { get; set; } = new();
        public List<SurveyQuestion> SubQuestions
        { get; set; } = new();

        // ── State ──────────────────────────────────────
        public bool IsNew { get; set; } = true;
        public string ErrorField { get; set; } = "";

        // ── Content helpers ────────────────────────────
        // Returns content for given language,
        // falls back to English (lang 1) if not found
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

        public string GetSubContent(int langId) =>
            SubContentByLang.TryGetValue(
                langId, out var v) ? v :
            SubContentByLang.TryGetValue(
                1, out var eng) ? eng : "";
    }
}