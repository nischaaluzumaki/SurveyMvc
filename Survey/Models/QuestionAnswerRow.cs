namespace Survey.Models
{
    public class QuestionAnswerRow
    {
        public int QuestionId { get; set; }
        public string QuestionSubId { get; set; } = "";
        public int? AnswerId { get; set; }
        public string Content { get; set; } = "";
        public string RequiredFlg { get; set; } = "0";
        public string ObjectType { get; set; }
        public int DigitNumber { get; set; }
    }
}