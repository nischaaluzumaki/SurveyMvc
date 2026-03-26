// Models/AnswerUpsertDto.cs
namespace SurveyAdmin.Models
{
    public class AnswerUpsertDto
    {
        public int QuestionId { get; set; }
        public int AnswerId { get; set; }
        public int Sort { get; set; }
        public string RegUser { get; set; } = "";
        public Dictionary<int, string> ContentByLang
        { get; set; } = new();

        public Dictionary<int, string> RemarkByLang
        { get; set; } = new();
    }
}