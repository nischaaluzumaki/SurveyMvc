namespace SurveyAdmin.Models
{
    public class SurveyQuestion
    {
        public int QuestionId { get; set; }
        public string ShopId { get; set; } = "";
        public string QuestionSubId { get; set; } = "";
        public int LanguageId { get; set; }
        public string QuestionContent { get; set; } = "";
        public string ObjectType { get; set; } = "1";
        public int DigitNumber { get; set; } = 0;
        public string RequiredFlg { get; set; } = "0";
        public string Reserve { get; set; } = "";
        public string Remark { get; set; } = "";
        public int Sort { get; set; }
    }
}