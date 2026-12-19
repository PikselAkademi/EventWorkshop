namespace EventWorkshop.API.DTOs.Auth;

/// <summary>Başarılı girişin döndürdüğü erişim bilgileri.</summary>
/// <param name="AccessToken">Korumalı çağrılarda Bearer token olarak gönderilecek JWT.</param>
/// <param name="ExpiresAt">Tokenın geçerliliğinin sona ereceği UTC zamanı.</param>
public sealed record TokenResult(string AccessToken, DateTimeOffset ExpiresAt);
