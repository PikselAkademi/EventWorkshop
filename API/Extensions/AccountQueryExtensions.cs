using EventWorkshop.API.DTOs.Accounts;
using EventWorkshop.API.Models.Entities;

namespace EventWorkshop.API.Extensions;

/// <summary>Hesap sorgularının istemciye açık profil alanlarını seçmesini sağlar.</summary>
public static class AccountQueryExtensions
{
    /// <summary>Hesap sorgusunu parola özeti içermeyen bir profil sorgusuna dönüştürür.</summary>
    /// <param name="source">Filtrelenmiş veya sıralanmış olabilen hesap sorgusu.</param>
    /// <returns>Çağıran kod çalıştırdığında yalnızca profil sütunlarını seçecek sorgu.</returns>
    public static IQueryable<Profile> PublicFields(this IQueryable<Account> source) =>
        source.Select(account => new Profile(
            account.Id, account.FullName, account.Email, account.Role, account.IsActive));
}
