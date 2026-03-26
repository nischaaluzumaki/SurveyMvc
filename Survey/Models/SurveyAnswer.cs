namespace Survey.Models
{
    public class SurveyAnswer
    {
        public int QuestionId { get; set; }
        public int AnswerId { get; set; }
        public int LanguageId { get; set; }
        public string AnswerContent { get; set; }
        public int Sort { get; set; }
    }
}