namespace Common.Models
{
    public class MessageItem
    {
        public string MessageId { get; set; } = "";
        public int LanguageId { get; set; }
        public string Content { get; set; } = "";
    }
}