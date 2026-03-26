namespace Survey.ViewModels
{
    public class SurveyCompleteViewModel
    {
        public string ShopId { get; set; } = "";
        public int SurveyId { get; set; }
        public string SubmittedAt { get; set; }
            = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss");

        // ── Localization ───────────────────────────
        public Dictionary<string, string> Words { get; set; }
            = new();
        public Dictionary<string, string> Messages { get; set; }
            = new();

        public string W(string key) =>
            Words.TryGetValue(key, out var v) ? v : "**" + key + "**";
        public string M(string key) =>
            Messages.TryGetValue(key, out var v) ? v : "**" + key + "**";
    }
}