namespace Common.Services
{
    public interface ILocalizationService
    {
        /// <summary>
        /// Get all words for a language.
        /// Returns Dictionary — key = ITEM_ID,
        /// value = CONTENT
        /// </summary>
        Task<Dictionary<string, string>> GetWordsAsync(
            int languageId);

        /// <summary>
        /// Get all messages for a language.
        /// Returns Dictionary — key = MESSAGE_ID,
        /// value = CONTENT
        /// </summary>
        Task<Dictionary<string, string>> GetMessagesAsync(
            int languageId);

        /// <summary>
        /// Get single word by item ID
        /// </summary>
        Task<string> GetWordAsync(
            string itemId,
            int languageId,
            string fallback = "");

        /// <summary>
        /// Get single message by message ID
        /// </summary>
        Task<string> GetMessageAsync(
            string messageId,
            int languageId,
            string fallback = "");
    }
}