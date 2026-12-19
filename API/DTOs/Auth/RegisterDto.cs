using System.ComponentModel.DataAnnotations;

namespace EventWorkshop.API.DTOs.Auth;

/// <summary>Yeni bir User hesabı açmak için gerekli bilgiler.</summary>
/// <param name="FullName">Kullanıcının görünen adı ve soyadı. En fazla 150 karakter.</param>
/// <param name="Email">Geçerli ve benzersiz e-posta adresi. En fazla 256 karakter.</param>
/// <param name="Password">Yeni hesap için 10–128 karakterlik parola.</param>
public record RegisterDto(
    [Required, MaxLength(150)] string FullName,
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, StringLength(128, MinimumLength = 10)] string Password);
