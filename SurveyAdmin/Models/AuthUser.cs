namespace SurveyAdmin.Models
{
    public class AuthUser
    {
        public int UserKeyId { get; set; }
        public string UserId { get; set; } = "";
        public string CompanyId { get; set; } = "";
        public string CompanyName { get; set; } = "";
        public string ShopId { get; set; } = "";
        public string ShopName { get; set; } = "";
        public string AuthorityType { get; set; } = "0";
        public int LanguageId { get; set; } = 1;
    }
}