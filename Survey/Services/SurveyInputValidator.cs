using Survey.Models;

namespace Survey.Services
{
    public interface ISurveyInputValidator
    {
        bool IsEmailFormatValid(string email);
        bool IsEmailLengthValid(string email, int maxLength);
        Dictionary<string, string> ValidateAnswers(
            List<QuestionAnswerRow> rows,
            List<SurveyQuestion> questions,
            Func<string, string> getMessage,
            int defaultTextMax);
    }

    public class SurveyInputValidator : ISurveyInputValidator
    {
        // Hard server-side cap — client cannot influence this
        private const int MaxQuestionsPerSubmission = 100;

        public bool IsEmailFormatValid(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return true;

            try
            {
                var addr = new System.Net.Mail
                    .MailAddress(email);
                // Reject "Display Name <addr>" format —
                // only bare addresses are valid here
                return addr.Address == email.Trim();
            }
            catch
            {
                return false;
            }
        }

        public bool IsEmailLengthValid(
            string email, int maxLength) =>
            string.IsNullOrEmpty(email) ||
            email.Length <= maxLength;

        public Dictionary<string, string> ValidateAnswers(
            List<QuestionAnswerRow> rows,
            List<SurveyQuestion> questions,
            Func<string, string> getMessage,
            int defaultTextMax)
        {
            var errors = new Dictionary<string, string>();

            // Server-side cap — ignore excess rows
            var cappedRows = rows
                .GroupBy(r => r.QuestionId)
                .Take(MaxQuestionsPerSubmission)
                .SelectMany(g => g)
                .ToList();

            foreach (var group in cappedRows
                .GroupBy(x => x.QuestionId))
            {
                var row = group.First();
                string key = $"answer_{row.QuestionId}";

                bool isText =
                    row.ObjectType == ObjectTypes.Textbox ||
                    row.ObjectType == ObjectTypes.Textarea;

                if (isText)
                {
                    if (row.RequiredFlg == "1" &&
                        string.IsNullOrWhiteSpace(row.Content))
                    {
                        errors[key] =
                            getMessage("MSG_REQUIRED");
                        continue;
                    }

                    // Use ONLY the server-side digit number —
                    // never trust the client-supplied value
                    var question = questions.FirstOrDefault(
                        q => q.QuestionId == row.QuestionId);

                    int effectiveMax = question?.DigitNumber > 0
                        ? question.DigitNumber
                        : defaultTextMax;

                    int len = row.Content?.Length ?? 0;
                    if (len > effectiveMax)
                    {
                        errors[key] = getMessage("MSG_MAX_CHARS")
                            .Replace("{0}",
                                effectiveMax.ToString());
                    }
                }
                else if (row.RequiredFlg == "1" &&
                         !group.Any(x => x.AnswerId != null))
                {
                    errors[key] = getMessage("MSG_REQUIRED");
                }
            }

            return errors;
        }
    }
}