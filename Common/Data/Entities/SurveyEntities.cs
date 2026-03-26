namespace Common.Data.Entities;

public class MessageEntity
{
    public string MessageId { get; set; } = string.Empty;
    public int LanguageId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public string? DelFlg { get; set; }
    public int? RegUser { get; set; }
    public DateTime? RegDtm { get; set; }
    public int? UpdUser { get; set; }
    public DateTime? UpdDtm { get; set; }
}

public class WordEntity
{
    public int WordsKeyId { get; set; }
    public string ItemId { get; set; } = string.Empty;
    public int LanguageId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public string? DelFlg { get; set; }
    public int? RegUser { get; set; }
    public DateTime? RegDtm { get; set; }
    public int? UpdUser { get; set; }
    public DateTime? UpdDtm { get; set; }
}

public class CustomerSurveyEntity
{
    public int SurveyId { get; set; }
    public int CompanyId { get; set; }
    public string ShopId { get; set; } = string.Empty;
    public string? MailAddress { get; set; }
    public DateTime? ProcessDtm { get; set; }
    public string? CheckFlg { get; set; }
    public string? Remark { get; set; }
    public string? DelFlg { get; set; }
    public string? RegUser { get; set; }
    public DateTime? RegDtm { get; set; }
    public string? UpdUser { get; set; }
    public DateTime? UpdDtm { get; set; }
}

public class CustomerSurveyDetailEntity
{
    public int DetailId { get; set; }
    public int SurveyId { get; set; }
    public int QuestionId { get; set; }
    public string QuestionSubId { get; set; } = string.Empty;
    public int? AnswerId { get; set; }
    public string? Content { get; set; }
    public int? Sort { get; set; }
    public string? DelFlg { get; set; }
    public string? RegUser { get; set; }
    public DateTime? RegDtm { get; set; }
    public string? UpdUser { get; set; }
    public DateTime? UpdDtm { get; set; }
}

public class ShopEntity
{
    public int ShopId { get; set; }
    public string ShopNameEng { get; set; } = string.Empty;
    public string? ShopNameJpn { get; set; }
    public string? ShopNameNep { get; set; }
    public int CompanyId { get; set; }
    public int? Sort { get; set; }
    public string? DelFlg { get; set; }
    public int? RegUser { get; set; }
    public DateTime? RegDtm { get; set; }
    public int? UpdUser { get; set; }
    public DateTime? UpdDtm { get; set; }
}

public class SurveyAnswerEntity
{
    public int QuestionId { get; set; }
    public int AnswerId { get; set; }
    public int LanguageId { get; set; }
    public string AnswerContent { get; set; } = string.Empty;
    public string? Remark { get; set; }
    public int? Sort { get; set; }
    public string? DelFlg { get; set; }
    public string? RegUser { get; set; }
    public DateTime? RegDtm { get; set; }
    public string? UpdUser { get; set; }
    public DateTime? UpdDtm { get; set; }
}

public class SurveyQuestionEntity
{
    public int QuestionId { get; set; }
    public string ShopId { get; set; } = string.Empty;
    public string QuestionSubId { get; set; } = string.Empty;
    public int LanguageId { get; set; }
    public string QuestionContent { get; set; } = string.Empty;
    public string ObjectType { get; set; } = string.Empty;
    public string? RequiredFlg { get; set; }
    public string? Reserve { get; set; }
    public string? Remark { get; set; }
    public int? Sort { get; set; }
    public string? DelFlg { get; set; }
    public string? RegUser { get; set; }
    public DateTime? RegDtm { get; set; }
    public string? UpdUser { get; set; }
    public DateTime? UpdDtm { get; set; }
    public int? DigitNumber { get; set; }
}

public class UserEntity
{
    public int UserKeyId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public int? ShopId { get; set; }
    public string AuthorityType { get; set; } = string.Empty;
    public string? DelFlg { get; set; }
    public int? RegUser { get; set; }
    public DateTime? RegDtm { get; set; }
    public int? UpdUser { get; set; }
    public DateTime? UpdDtm { get; set; }
}

public class CompanyEntity
{
    public int CompanyId { get; set; }
    public string CompanyNameEng { get; set; } = string.Empty;
    public string? CompanyNameJpn { get; set; }
    public string? CompanyNameNep { get; set; }
    public string? DelFlg { get; set; }
}
