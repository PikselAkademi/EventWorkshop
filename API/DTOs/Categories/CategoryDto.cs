using System.ComponentModel.DataAnnotations;

namespace EventWorkshop.API.DTOs.Categories;

/// <summary>Kategori oluşturma ve yeniden adlandırma isteklerinin gövdesi.</summary>
/// <param name="Name">Kategorinin görünen adı. Alan zorunludur ve en fazla 80 karakter olabilir.</param>
public record CategoryDto([Required, MaxLength(80)] string Name);
