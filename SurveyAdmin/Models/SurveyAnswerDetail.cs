namespace SurveyAdmin.Models
{
    public class SurveyAnswerDetail
    {
        public int QuestionId { get; set; }
        public string QuestionSubId { get; set; } = "";
        public int? AnswerId { get; set; }
        public string Content { get; set; } = "";
        public string AnswerContent { get; set; } = "";
        public string Answer { get; set; } = "";
    }
}