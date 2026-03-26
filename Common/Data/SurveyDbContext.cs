using Common.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Common.Data;

public class SurveyDbContext : DbContext
{
    public SurveyDbContext(DbContextOptions<SurveyDbContext> options)
        : base(options)
    {
    }

    public DbSet<MessageEntity> Messages => Set<MessageEntity>();
    public DbSet<WordEntity> Words => Set<WordEntity>();
    public DbSet<CustomerSurveyEntity> CustomerSurveys => Set<CustomerSurveyEntity>();
    public DbSet<CustomerSurveyDetailEntity> CustomerSurveyDetails => Set<CustomerSurveyDetailEntity>();
    public DbSet<ShopEntity> Shops => Set<ShopEntity>();
    public DbSet<SurveyAnswerEntity> SurveyAnswers => Set<SurveyAnswerEntity>();
    public DbSet<SurveyQuestionEntity> SurveyQuestions => Set<SurveyQuestionEntity>();
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<CompanyEntity> Companies => Set<CompanyEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("public");

        modelBuilder.Entity<MessageEntity>(entity =>
        {
            entity.ToTable("m_message");
            entity.HasKey(x => new { x.MessageId, x.LanguageId });
            entity.HasIndex(x => new { x.LanguageId, x.DelFlg });
            entity.Property(x => x.MessageId).HasColumnName("message_id").HasMaxLength(30);
            entity.Property(x => x.LanguageId).HasColumnName("language_id");
            entity.Property(x => x.Content).HasColumnName("content").HasMaxLength(100);
            entity.Property(x => x.Remark).HasColumnName("remark").HasMaxLength(50);
            entity.Property(x => x.DelFlg).HasColumnName("del_flg").HasMaxLength(1);
            entity.Property(x => x.RegUser).HasColumnName("reg_user");
            entity.Property(x => x.RegDtm).HasColumnName("reg_dtm");
            entity.Property(x => x.UpdUser).HasColumnName("upd_user");
            entity.Property(x => x.UpdDtm).HasColumnName("upd_dtm");
        });

        modelBuilder.Entity<WordEntity>(entity =>
        {
            entity.ToTable("m_words");
            entity.HasKey(x => new { x.ItemId, x.LanguageId });
            entity.HasIndex(x => new { x.LanguageId, x.DelFlg });
            entity.Property(x => x.WordsKeyId).HasColumnName("words_key_id").ValueGeneratedOnAdd();
            entity.Property(x => x.ItemId).HasColumnName("item_id").HasMaxLength(40);
            entity.Property(x => x.LanguageId).HasColumnName("language_id");
            entity.Property(x => x.Content).HasColumnName("content").HasMaxLength(500);
            entity.Property(x => x.Remark).HasColumnName("remark").HasMaxLength(50);
            entity.Property(x => x.DelFlg).HasColumnName("del_flg").HasMaxLength(1);
            entity.Property(x => x.RegUser).HasColumnName("reg_user");
            entity.Property(x => x.RegDtm).HasColumnName("reg_dtm");
            entity.Property(x => x.UpdUser).HasColumnName("upd_user");
            entity.Property(x => x.UpdDtm).HasColumnName("upd_dtm");
        });

        modelBuilder.Entity<CustomerSurveyEntity>(entity =>
        {
            entity.ToTable("t_customer_survey");
            entity.HasKey(x => x.SurveyId);
            entity.HasIndex(x => new { x.CompanyId, x.DelFlg, x.ProcessDtm });
            entity.HasIndex(x => new { x.CompanyId, x.SurveyId });
            entity.Property(x => x.SurveyId).HasColumnName("survey_id").ValueGeneratedOnAdd();
            entity.Property(x => x.CompanyId).HasColumnName("company_id");
            entity.Property(x => x.ShopId).HasColumnName("shop_id").HasMaxLength(6);
            entity.Property(x => x.MailAddress).HasColumnName("mail_address").HasMaxLength(50);
            entity.Property(x => x.ProcessDtm).HasColumnName("process_dtm");
            entity.Property(x => x.CheckFlg).HasColumnName("check_flg").HasMaxLength(1);
            entity.Property(x => x.Remark).HasColumnName("remark").HasMaxLength(100);
            entity.Property(x => x.DelFlg).HasColumnName("del_flg").HasMaxLength(1);
            entity.Property(x => x.RegUser).HasColumnName("reg_user").HasMaxLength(50);
            entity.Property(x => x.RegDtm).HasColumnName("reg_dtm");
            entity.Property(x => x.UpdUser).HasColumnName("upd_user").HasMaxLength(50);
            entity.Property(x => x.UpdDtm).HasColumnName("upd_dtm");
        });

        modelBuilder.Entity<CustomerSurveyDetailEntity>(entity =>
        {
            entity.ToTable("t_customer_survey_detail");
            entity.HasKey(x => x.DetailId);
            entity.HasIndex(x => new { x.SurveyId, x.DelFlg });
            entity.Property(x => x.DetailId).HasColumnName("detail_id").ValueGeneratedOnAdd();
            entity.Property(x => x.SurveyId).HasColumnName("survey_id");
            entity.Property(x => x.QuestionId).HasColumnName("question_id");
            entity.Property(x => x.QuestionSubId).HasColumnName("question_sub_id").HasMaxLength(20);
            entity.Property(x => x.AnswerId).HasColumnName("answer_id");
            entity.Property(x => x.Content).HasColumnName("content").HasMaxLength(200);
            entity.Property(x => x.Sort).HasColumnName("sort");
            entity.Property(x => x.DelFlg).HasColumnName("del_flg").HasMaxLength(1);
            entity.Property(x => x.RegUser).HasColumnName("reg_user").HasMaxLength(50);
            entity.Property(x => x.RegDtm).HasColumnName("reg_dtm");
            entity.Property(x => x.UpdUser).HasColumnName("upd_user").HasMaxLength(50);
            entity.Property(x => x.UpdDtm).HasColumnName("upd_dtm");
        });

        modelBuilder.Entity<ShopEntity>(entity =>
        {
            entity.ToTable("t_shop");
            entity.HasKey(x => x.ShopId);
            entity.HasIndex(x => new { x.CompanyId, x.DelFlg, x.Sort });
            entity.Property(x => x.ShopId).HasColumnName("shop_id");
            entity.Property(x => x.ShopNameEng).HasColumnName("shop_name_eng").HasMaxLength(50);
            entity.Property(x => x.ShopNameJpn).HasColumnName("shop_name_jpn").HasMaxLength(50);
            entity.Property(x => x.ShopNameNep).HasColumnName("shop_name_nep").HasMaxLength(50);
            entity.Property(x => x.CompanyId).HasColumnName("company_id");
            entity.Property(x => x.Sort).HasColumnName("sort");
            entity.Property(x => x.DelFlg).HasColumnName("del_flg").HasMaxLength(1);
            entity.Property(x => x.RegUser).HasColumnName("reg_user");
            entity.Property(x => x.RegDtm).HasColumnName("reg_dtm");
            entity.Property(x => x.UpdUser).HasColumnName("upd_user");
            entity.Property(x => x.UpdDtm).HasColumnName("upd_dtm");
        });

        modelBuilder.Entity<SurveyAnswerEntity>(entity =>
        {
            entity.ToTable("t_survey_answer");
            entity.HasKey(x => new { x.QuestionId, x.AnswerId, x.LanguageId });
            entity.HasIndex(x => new { x.QuestionId, x.LanguageId, x.DelFlg, x.Sort });
            entity.Property(x => x.QuestionId).HasColumnName("question_id");
            entity.Property(x => x.AnswerId).HasColumnName("answer_id");
            entity.Property(x => x.LanguageId).HasColumnName("language_id");
            entity.Property(x => x.AnswerContent).HasColumnName("answer_content").HasMaxLength(100);
            entity.Property(x => x.Remark).HasColumnName("remark").HasMaxLength(300);
            entity.Property(x => x.Sort).HasColumnName("sort");
            entity.Property(x => x.DelFlg).HasColumnName("del_flg").HasMaxLength(1);
            entity.Property(x => x.RegUser).HasColumnName("reg_user").HasMaxLength(50);
            entity.Property(x => x.RegDtm).HasColumnName("reg_dtm");
            entity.Property(x => x.UpdUser).HasColumnName("upd_user").HasMaxLength(50);
            entity.Property(x => x.UpdDtm).HasColumnName("upd_dtm");
        });

        modelBuilder.Entity<SurveyQuestionEntity>(entity =>
        {
            entity.ToTable("t_survey_question");
            entity.HasKey(x => new { x.QuestionId, x.ShopId, x.QuestionSubId, x.LanguageId });
            entity.HasIndex(x => new { x.ShopId, x.LanguageId, x.DelFlg, x.QuestionSubId, x.Sort, x.QuestionId });
            entity.Property(x => x.QuestionId).HasColumnName("question_id");
            entity.Property(x => x.ShopId).HasColumnName("shop_id").HasMaxLength(6);
            entity.Property(x => x.QuestionSubId).HasColumnName("question_sub_id").HasMaxLength(20);
            entity.Property(x => x.LanguageId).HasColumnName("language_id");
            entity.Property(x => x.QuestionContent).HasColumnName("question_content").HasMaxLength(300);
            entity.Property(x => x.ObjectType).HasColumnName("object_type").HasMaxLength(15);
            entity.Property(x => x.RequiredFlg).HasColumnName("required_flg").HasMaxLength(1);
            entity.Property(x => x.Reserve).HasColumnName("reserve").HasMaxLength(30);
            entity.Property(x => x.Remark).HasColumnName("remark").HasMaxLength(300);
            entity.Property(x => x.Sort).HasColumnName("sort");
            entity.Property(x => x.DelFlg).HasColumnName("del_flg").HasMaxLength(1);
            entity.Property(x => x.RegUser).HasColumnName("reg_user").HasMaxLength(50);
            entity.Property(x => x.RegDtm).HasColumnName("reg_dtm");
            entity.Property(x => x.UpdUser).HasColumnName("upd_user").HasMaxLength(50);
            entity.Property(x => x.UpdDtm).HasColumnName("upd_dtm");
            entity.Property(x => x.DigitNumber).HasColumnName("digit_number");
        });

        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.ToTable("t_user");
            entity.HasKey(x => x.UserId);
            entity.Property(x => x.UserKeyId).HasColumnName("user_key_id").ValueGeneratedOnAdd();
            entity.Property(x => x.UserId).HasColumnName("user_id").HasMaxLength(50);
            entity.Property(x => x.Password).HasColumnName("password").HasMaxLength(32);
            entity.Property(x => x.CompanyId).HasColumnName("company_id");
            entity.Property(x => x.ShopId).HasColumnName("shop_id");
            entity.Property(x => x.AuthorityType).HasColumnName("authority_type").HasMaxLength(2);
            entity.Property(x => x.DelFlg).HasColumnName("del_flg").HasMaxLength(1);
            entity.Property(x => x.RegUser).HasColumnName("reg_user");
            entity.Property(x => x.RegDtm).HasColumnName("reg_dtm");
            entity.Property(x => x.UpdUser).HasColumnName("upd_user");
            entity.Property(x => x.UpdDtm).HasColumnName("upd_dtm");
        });

        modelBuilder.Entity<CompanyEntity>(entity =>
        {
            entity.ToTable("t_company");
            entity.HasKey(x => x.CompanyId);
            entity.Property(x => x.CompanyId).HasColumnName("company_id");
            entity.Property(x => x.CompanyNameEng).HasColumnName("company_name_eng").HasMaxLength(50);
            entity.Property(x => x.CompanyNameJpn).HasColumnName("company_name_jpn").HasMaxLength(50);
            entity.Property(x => x.CompanyNameNep).HasColumnName("company_name_nep").HasMaxLength(50);
            entity.Property(x => x.DelFlg).HasColumnName("del_flg").HasMaxLength(1);
        });
    }
}
