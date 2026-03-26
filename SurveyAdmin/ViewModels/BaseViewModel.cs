

namespace SurveyAdmin.ViewModels
{
    public abstract class BaseViewModel
    {
        // ── Localization ───────────────────────────
        public Dictionary<string, string> Words { get; set; }
            = new();
        public Dictionary<string, string> Messages { get; set; }
            = new();

        // ── User info ──────────────────────────────
        public string UserId { get; set; } = "";
        public string CompanyName { get; set; } = "";
        public string ShopName { get; set; } = "";
        public string ShopId { get; set; } = "";
        public string CompanyId { get; set; } = "";
        public bool IsCompanyAuth { get; set; }
        public int LanguageId { get; set; } = 1;

        // ── Alert / Error ──────────────────────────
        public string AlertMsg { get; set; } = "";
        public string ErrorMsg { get; set; } = "";

        // ── Localization helpers ───────────────────
        public string W(string key) =>
            Words.TryGetValue(key, out var v) ? v : "**" + key + "**";

        public string M(string key) =>
            Messages.TryGetValue(key, out var v) ? v : "**" + key + "**";

        // ── Display helpers ────────────────────────
        public string ShopInfo =>
            IsCompanyAuth ||
            string.IsNullOrEmpty(ShopName)
                ? CompanyName
                : $"{CompanyName}　{ShopName}";

        public bool HasAlert =>
            !string.IsNullOrEmpty(AlertMsg);

        public bool HasError =>
            !string.IsNullOrEmpty(ErrorMsg);
    }
}