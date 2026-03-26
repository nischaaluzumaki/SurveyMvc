using SurveyAdmin.ViewModels.Question;

namespace SurveyAdmin.Services
{
    public class ValidationResult
    {
        public string Message { get; set; } = "";
        public string Field { get; set; } = "";
        public bool HasError => !string.IsNullOrEmpty(Message);
    }

    public interface IQuestionValidationService
    {
        ValidationResult ValidateQuestion(
            QuestionFormViewModel vm,
            Func<string, string> getMessage,
            Func<string, string> getWord);

        ValidationResult ValidateSubQuestion(
            QuestionFormViewModel vm,
            Func<string, string> getMessage,
            Func<string, string> getWord);

        ValidationResult ValidateAnswer(
            AnswerFormViewModel vm,
            Func<string, string> getMessage,
            Func<string, string> getWord);
    }

    public class QuestionValidationService : IQuestionValidationService
    {
        private const int MaxQuestionContent = 300;
        private const int MaxRemark = 300;
        private const int MaxAnswerContent = 100;
        private const int MaxAnswerRemark = 300;

        public ValidationResult ValidateQuestion(
            QuestionFormViewModel vm,
            Func<string, string> getMessage,
            Func<string, string> getWord)
        {
            var result = new ValidationResult();

            vm.ContentByLang.TryGetValue(1, out string engContent);
            if (string.IsNullOrWhiteSpace(engContent))
            {
                result.Message = getMessage("MSG_QUESTION_REQUIRED");
                result.Field = "question_content_1";
                return result;
            }

            foreach (var kv in vm.ContentByLang)
            {
                if (!string.IsNullOrEmpty(kv.Value) &&
                    kv.Value.Length > MaxQuestionContent)
                {
                    result.Message = getMessage("MSG_MAX_CHARS")
                        .Replace("{field}",
                            getWord("QuestionContent"))
                        .Replace("{0}", MaxQuestionContent.ToString());
                    result.Field = $"question_content_{kv.Key}";
                    return result;
                }
            }

            if (vm.ObjectType == "3" && vm.Reserve == "2")
            {
                vm.RemarkByLang.TryGetValue(1, out string engRemark);
                if (string.IsNullOrWhiteSpace(engRemark))
                {
                    result.Message = getMessage("MSG_REQUIRED");
                    result.Field = "remark_1";
                    return result;
                }

                foreach (var kv in vm.RemarkByLang)
                {
                    if (!string.IsNullOrEmpty(kv.Value) &&
                        kv.Value.Length > MaxRemark)
                    {
                        result.Message = getMessage("MSG_MAX_CHARS")
                            .Replace("{field}", getWord("Remark"))
                            .Replace("{0}", MaxRemark.ToString());
                        result.Field = $"remark_{kv.Key}";
                        return result;
                    }
                }
            }

            return result;
        }

        public ValidationResult ValidateSubQuestion(
            QuestionFormViewModel vm,
            Func<string, string> getMessage,
            Func<string, string> getWord)
        {
            var result = new ValidationResult();

            vm.SubContentByLang.TryGetValue(1, out string engSub);
            if (string.IsNullOrWhiteSpace(engSub))
            {
                result.Message = getMessage("MSG_SUBQ_REQUIRED");
                result.Field = "sub_content_1";
                return result;
            }

            foreach (var kv in vm.SubContentByLang)
            {
                if (!string.IsNullOrEmpty(kv.Value) &&
                    kv.Value.Length > MaxQuestionContent)
                {
                    result.Message = getMessage("MSG_MAX_CHARS")
                        .Replace("{field}",
                            getWord("SubQuestionContent"))
                        .Replace("{0}", MaxQuestionContent.ToString());
                    result.Field = $"sub_content_{kv.Key}";
                    return result;
                }
            }

            return result;
        }

        public ValidationResult ValidateAnswer(
            AnswerFormViewModel vm,
            Func<string, string> getMessage,
            Func<string, string> getWord)
        {
            var result = new ValidationResult();

            vm.ContentByLang.TryGetValue(1, out string engContent);
            if (string.IsNullOrWhiteSpace(engContent))
            {
                result.Message = getMessage("MSG_ANSWER_REQUIRED");
                result.Field = "answer_content_1";
                return result;
            }

            foreach (var kv in vm.ContentByLang)
            {
                if (!string.IsNullOrEmpty(kv.Value) &&
                    kv.Value.Length > MaxAnswerContent)
                {
                    result.Message = getMessage("MSG_MAX_CHARS")
                        .Replace("{field}", getWord("AnswerContent"))
                        .Replace("{0}", MaxAnswerContent.ToString());
                    result.Field = $"answer_content_{kv.Key}";
                    return result;
                }
            }

            foreach (var kv in vm.RemarkByLang)
            {
                if (!string.IsNullOrEmpty(kv.Value) &&
                    kv.Value.Length > MaxAnswerRemark)
                {
                    result.Message = getMessage("MSG_MAX_CHARS")
                        .Replace("{field}", getWord("Remark"))
                        .Replace("{0}", MaxAnswerRemark.ToString());
                    result.Field = $"answer_remark_{kv.Key}";
                    return result;
                }
            }

            return result;
        }
    }
}
