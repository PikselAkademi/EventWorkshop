using System.ComponentModel.DataAnnotations;

namespace EventWorkshop.API.Models.Entities;

/// <summary>Etkinlik kataloğunda yer alan ve katılımcı kaydı alabilen veritabanı kaydı.</summary>
public class Event
{
    /// <summary>Etkinlik rotalarında ve katılımcı kayıtlarında kullanılan kimlik.</summary>
    public int Id { get; set; }

    /// <summary>Etkinliğin kategoriye bağlandığı yabancı anahtar.</summary>
    public int CategoryId { get; set; }

    /// <summary>Etkinliğin bağlı olduğu kategoriye erişmek için kullanılan EF Core gezinme özelliği.</summary>
    public Category Category { get; set; } = null!;

    /// <summary>Etkinliği oluşturan hesabın yabancı anahtarı.</summary>
    public int CreatedById { get; set; }

    /// <summary>Etkinliği oluşturan hesaba erişmek için kullanılan EF Core gezinme özelliği.</summary>
    public Account CreatedBy { get; set; } = null!;

    /// <summary>Katalogda gösterilen ve metin aramasında kullanılan başlık.</summary>
    [MaxLength(150)] public required string Title { get; set; }

    /// <summary>Etkinlik hakkında isteğe bağlı ayrıntı. Varsayılan değer boş metindir.</summary>
    [MaxLength(2000)] public string Description { get; set; } = "";

    /// <summary>Etkinliğin yapılacağı yer.</summary>
    [MaxLength(180)] public required string Location { get; set; }

    /// <summary>Etkinliğin başlangıç zamanı. Katılımcı kaydı bu anda kapanır.</summary>
    public DateTimeOffset StartDate { get; set; }

    /// <summary>Etkinliğin başlangıçtan sonra gelen bitiş zamanı.</summary>
    public DateTimeOffset EndDate { get; set; }

    /// <summary>Etkinlik için izin verilen toplam katılımcı sayısı.</summary>
    public int Capacity { get; set; }

    /// <summary>Etkinliğin aktif katalogda yer alıp almadığını belirler. Pasif etkinlik kayıt almaz.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Etkinlik nesnesi oluşturulurken atanan UTC zamanı.</summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Kontenjan kullanımını belirleyen bağlı katılımcı kayıtları.</summary>
    public List<Registration> Registrations { get; } = [];
}
