using SurveyAdmin.Models;

namespace SurveyAdmin.ViewModels.Survey
{
    public class SurveyListViewModel : BaseViewModel
    {
        // ── Search filters ─────────────────────────
        public string ShopIdFilter { get; set; } = "";
        public string SurveyFrom { get; set; } = "";
        public string SurveyTo { get; set; } = "";
        public int CurrentPage { get; set; } = 1;

        // ── Data ───────────────────────────────────
        public List<SurveyListItem> Items { get; set; }
            = new();
        public List<ShopItem> Shops { get; set; }
            = new();
        public PagingInfo Paging { get; set; }
            = new();
    }
}