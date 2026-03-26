namespace SurveyAdmin.Models
{
    public class SurveyQuestionDetail
    {
        public int QuestionId { get; set; }
        public string QuestionSubId { get; set; } = "";
        public string QuestionContent { get; set; } = "";
        public string Reserve { get; set; } = "";
        public string Remark { get; set; } = "";
        public int Sort { get; set; }
    }
}