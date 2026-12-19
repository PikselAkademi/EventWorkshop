namespace EventWorkshop.API.Constants;

/// <summary>Hesaplarda, JWT rol bilgisinde ve erişim kurallarında ortak kullanılan rol adları.</summary>
public static class Roles
{
    /// <summary>Hesap ve etkinlik yönetimi işlemlerine erişen yönetici rolü.</summary>
    public const string Admin = "Admin";

    /// <summary>Kendi profilini ve katılımcı kayıtlarını yönetebilen varsayılan hesap rolü.</summary>
    public const string User = "User";
}
