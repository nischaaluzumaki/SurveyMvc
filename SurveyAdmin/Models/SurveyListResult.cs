namespace SurveyAdmin.Models
{
    public class SurveyListResult
    {
        public List<SurveyListItem> Items { get; set; } = new();
        public int TotalCount { get; set; }
    }
}