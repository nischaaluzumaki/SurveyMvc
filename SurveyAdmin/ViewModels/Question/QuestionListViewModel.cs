using SurveyAdmin.Models;

namespace SurveyAdmin.ViewModels.Question
{
    public class QuestionListViewModel : BaseViewModel
    {
        public string SelectedShopId { get; set; }
            = "";
        public List<ShopItem> Shops { get; set; }
            = new();
        public List<SurveyQuestion> Questions { get; set; }
            = new();
    }
}