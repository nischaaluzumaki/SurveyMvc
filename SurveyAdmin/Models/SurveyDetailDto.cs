namespace SurveyAdmin.Models
{
    public class SurveyDetailDto
    {
        public string SurveyId { get; set; } = "";
        public string ShopName { get; set; } = "";
        public string MailAddress { get; set; } = "";
        public string ProcessDtm { get; set; } = "";
        public string CheckFlg { get; set; } = "0";
        public string Remark { get; set; } = "";
    }
}