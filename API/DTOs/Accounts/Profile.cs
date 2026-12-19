namespace EventWorkshop.API.DTOs.Accounts;

/// <summary>Hesabın istemciye gösterilen profil bilgileri.</summary>
/// <param name="Id">Hesabın kimliği.</param>
/// <param name="FullName">Görünen ad ve soyad.</param>
/// <param name="Email">Hesabın e-posta adresi.</param>
/// <param name="Role">Hesabın <c>User</c> veya <c>Admin</c> rolü.</param>
/// <param name="IsActive">Hesabın oturum açmaya ve korumalı uçları kullanmaya uygun olup olmadığı.</param>
public record Profile(int Id, string FullName, string Email, string Role, bool IsActive);
