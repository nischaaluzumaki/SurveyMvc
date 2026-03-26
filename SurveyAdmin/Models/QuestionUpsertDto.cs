// Models/QuestionUpsertDto.cs
namespace SurveyAdmin.Models
{
    public class QuestionUpsertDto
    {
        public int QuestionId { get; set; }
        public string ShopId { get; set; } = "";
        public string QuestionSubId { get; set; } = "";
        public string ObjectType { get; set; } = "";
        public int DigitNumber { get; set; }
        public string RequiredFlg { get; set; } = "0";
        public string Reserve { get; set; } = "";
        public int Sort { get; set; }
        public string RegUser { get; set; } = "";

        public Dictionary<int, string> ContentByLang
        { get; set; } = new();

        public Dictionary<int, string> RemarkByLang
        { get; set; } = new();
    }
}