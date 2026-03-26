namespace SurveyAdmin.Models
{
    public class SurveyDetailResult
    {
        public SurveyDetailDto Survey { get; set; }
        public List<SurveyQuestionDetail> Questions { get; set; } = new();
        public List<SurveyQuestionDetail> SubQuestions { get; set; } = new();
        public List<SurveyAnswerDetail> Answers { get; set; } = new();
    }
}