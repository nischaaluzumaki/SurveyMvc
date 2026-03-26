namespace SurveyAdmin.Models
{
    public class SurveySearchDto
    {
        public string CompanyId { get; set; } = "";
        public string ShopId { get; set; } = "";
        public string SurveyFrom { get; set; } = "";
        public string SurveyTo { get; set; } = "";
        public int LanguageId { get; set; } = 1;
    }
}