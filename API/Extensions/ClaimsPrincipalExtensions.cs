using System.Security.Claims;

namespace EventWorkshop.API.Extensions;

/// <summary>Kimliği doğrulanmış isteklerde JWT içindeki hesap kimliğine erişim sağlar.</summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>Hesap kimliğini tokenın <c>sub</c> alanından okur.</summary>
    /// <param name="user">JWT doğrulaması sırasında sayısal hesap kimliği kontrol edilmiş oturum sahibi.</param>
    /// <returns>Veritabanındaki hesabın sayısal kimliği.</returns>
    public static int AccountId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue("sub")!);
}
