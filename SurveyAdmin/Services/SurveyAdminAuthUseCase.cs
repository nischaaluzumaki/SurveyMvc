using Common.Data;
using Microsoft.EntityFrameworkCore;
using SurveyAdmin.Models;

namespace SurveyAdmin.Services
{
    public class SurveyAdminAuthUseCase : ISurveyAdminAuthUseCase
    {
        private readonly SurveyDbContext _db;

        public SurveyAdminAuthUseCase(SurveyDbContext db)
        {
            _db = db;
        }

        public async Task<AuthUser?> LoginAsync(
            string userId,
            string password,
            int languageId)
        {
            var row = await (
                from u in _db.Users.AsNoTracking()
                join c in _db.Companies.AsNoTracking()
                    on u.CompanyId equals c.CompanyId
                join s in _db.Shops.AsNoTracking()
                    on new { ShopId = (u.ShopId ?? 0), u.CompanyId }
                    equals new { s.ShopId, s.CompanyId } into sj
                from s in sj.DefaultIfEmpty()
                where (u.DelFlg ?? "0") == "0"
                      && (c.DelFlg ?? "0") == "0"
                      && u.UserId == userId
                      && u.Password == password
                select new
                {
                    u.UserKeyId,
                    u.UserId,
                    u.CompanyId,
                    u.ShopId,
                    u.AuthorityType,
                    c.CompanyNameEng,
                    c.CompanyNameJpn,
                    c.CompanyNameNep,
                    ShopNameEng = s != null ? s.ShopNameEng : "",
                    ShopNameJpn = s != null ? s.ShopNameJpn : null,
                    ShopNameNep = s != null ? s.ShopNameNep : null
                })
                .FirstOrDefaultAsync();

            if (row == null)
            {
                return null;
            }

            return new AuthUser
            {
                UserKeyId = row.UserKeyId,
                UserId = row.UserId,
                CompanyId = row.CompanyId.ToString(),
                CompanyName = languageId switch
                {
                    2 => string.IsNullOrWhiteSpace(row.CompanyNameJpn) ? row.CompanyNameEng : row.CompanyNameJpn,
                    3 => string.IsNullOrWhiteSpace(row.CompanyNameNep) ? row.CompanyNameEng : row.CompanyNameNep,
                    _ => row.CompanyNameEng
                },
                ShopId = (row.ShopId ?? 0).ToString(),
                ShopName = languageId switch
                {
                    2 => string.IsNullOrWhiteSpace(row.ShopNameJpn) ? row.ShopNameEng : row.ShopNameJpn ?? row.ShopNameEng,
                    3 => string.IsNullOrWhiteSpace(row.ShopNameNep) ? row.ShopNameEng : row.ShopNameNep ?? row.ShopNameEng,
                    _ => row.ShopNameEng
                },
                AuthorityType = row.AuthorityType,
                LanguageId = languageId
            };
        }
    }
}
