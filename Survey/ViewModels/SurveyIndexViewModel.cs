using Survey.Models;

namespace Survey.ViewModels
{
    public class SurveyIndexViewModel
    {
        public string ShopId { get; set; } = "";
        public string ShopName { get; set; } = "";
        public int LanguageId { get; set; } = 1;

        public List<SurveyQuestion> Questions { get; set; }
            = new();
        public List<SurveyQuestion> SubQuestions { get; set; }
            = new();
        public List<SurveyAnswer> Answers { get; set; }
            = new();

        public Dictionary<string, string> ErrorList { get; set; }
            = new();

        public SavedFormData SavedForm { get; set; }

        public string QuestionIdAll { get; set; } = "";
        public string SubQuestionIdAll { get; set; } = "";

        public bool HasErrors =>
            ErrorList != null && ErrorList.Any();

        public bool HasMailError =>
            ErrorList != null &&
            ErrorList.ContainsKey("mail");

        // ── Localization ───────────────────────────
        public Dictionary<string, string> Words { get; set; }
            = new();
        public Dictionary<string, string> Messages { get; set; }
            = new();

        public string W(string key) =>
            Words.TryGetValue(key, out var v) ? v : key;

        public string M(string key) =>
            Messages.TryGetValue(key, out var v) ? v : key;
    }
}