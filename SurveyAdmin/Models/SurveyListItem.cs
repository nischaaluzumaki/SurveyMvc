namespace SurveyAdmin.Models
{
    public class SurveyListItem
    {
        public int SurveyId { get; set; }
        public string ShopId { get; set; } = "";
        public string ShopName { get; set; } = "";
        public string MailAddress { get; set; } = "";
        public string ProcessDtm { get; set; } = "";
        public string CheckFlg { get; set; } = "0";
        public string Remark { get; set; } = "";
    }
}