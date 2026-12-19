namespace EventWorkshop.API.Constants;

/// <summary>Genel API sınırına ek olarak belirli işlemlere uygulanan hız politikalarının adları.</summary>
public static class RateLimitPolicies
{
    /// <summary>Giriş denemelerinin IP başına sınırı.</summary>
    public const string Login = "login";

    /// <summary>Yeni hesap açma isteklerinin IP başına sınırı.</summary>
    public const string AccountRegistration = "account-registration";

    /// <summary>Etkinliğe kayıt olma ve kaydı iptal etme işlemlerinin ortak sınırı.</summary>
    public const string RegistrationChanges = "registration-changes";
}
