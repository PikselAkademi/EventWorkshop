using System.ComponentModel.DataAnnotations;

namespace EventWorkshop.API.DTOs.Accounts;

/// <summary>Bir hesabın aktiflik durumunu değiştiren istek gövdesi.</summary>
/// <param name="IsActive"><c>true</c> hesabı etkinleştirir, <c>false</c> devre dışı bırakır. Alan zorunludur.</param>
public record StatusDto([Required] bool? IsActive);
