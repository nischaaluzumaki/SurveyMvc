namespace SurveyAdmin.Models
{
    public class SurveyUpdateDto
    {
        public string SurveyId { get; set; } = "";
        public string CompanyId { get; set; } = "";
        public string CheckFlg { get; set; } = "0";
        public string Remark { get; set; } = "";
        public string UpdateUser { get; set; } = "";
    }
}