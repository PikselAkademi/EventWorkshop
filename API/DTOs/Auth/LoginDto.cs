using System.ComponentModel.DataAnnotations;

namespace EventWorkshop.API.DTOs.Auth;

/// <summary>Token almak için gönderilen hesap bilgileri.</summary>
/// <param name="Email">Hesabın e-posta adresi. En fazla 256 karakter.</param>
/// <param name="Password">Hesabın parolası. En fazla 128 karakter.</param>
public record LoginDto(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(128)] string Password);
