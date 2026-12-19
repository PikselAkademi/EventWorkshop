using System.ComponentModel.DataAnnotations;
using EventWorkshop.API.Constants;

namespace EventWorkshop.API.Models.Entities;

/// <summary>Kimlik doğrulama ve rol kontrolü için veritabanında saklanan kullanıcı hesabı.</summary>
public class Account
{
    /// <summary>Hesabın veritabanı kimliği. JWT'nin <c>sub</c> alanında da kullanılır.</summary>
    public int Id { get; set; }

    /// <summary>Profil ve katılımcı listelerinde gösterilen ad ve soyad.</summary>
    [MaxLength(150)] public required string FullName { get; set; }

    /// <summary>Oturum açmak için kullanılan benzersiz e-posta adresi.</summary>
    [MaxLength(256)] public required string Email { get; set; }

    /// <summary>Parolayı doğrulamak için kullanılan özet. Profil yanıtlarına dahil edilmez.</summary>
    [MaxLength(512)] public string PasswordHash { get; set; } = "";

    /// <summary>Hesabın erişim rolü. Yeni hesapların varsayılan rolü <c>User</c> değeridir.</summary>
    [MaxLength(20)] public string Role { get; set; } = Roles.User;

    /// <summary>Hesabın giriş yapmasına ve korumalı uçlara erişmesine izin verilip verilmediği.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Hesap nesnesi oluşturulurken atanan UTC zamanı.</summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
