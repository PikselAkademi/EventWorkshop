using System.ComponentModel.DataAnnotations;

namespace EventWorkshop.API.Models.Entities;

/// <summary>Etkinlikleri gruplandırmak için kullanılan kategori.</summary>
public class Category
{
    /// <summary>Etkinlik isteklerinde <c>categoryId</c> olarak kullanılan kategori kimliği.</summary>
    public int Id { get; set; }

    /// <summary>Kategorinin görünen adı.</summary>
    [MaxLength(80)] public required string Name { get; set; }
}
