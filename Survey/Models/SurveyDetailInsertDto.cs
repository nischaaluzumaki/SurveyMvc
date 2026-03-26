namespace Survey.Models
{
    public class SurveyDetailInsertDto
    {
        public int QuestionId { get; set; }
        public string QuestionSubId { get; set; }
        public int? AnswerId { get; set; }
        public string Content { get; set; }
        public int Sort { get; set; }
        public string RegUser { get; set; }
    }
}