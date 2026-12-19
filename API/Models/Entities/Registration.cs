using System.ComponentModel.DataAnnotations;

namespace EventWorkshop.API.Models.Entities;

/// <summary>Bir hesabı katıldığı etkinliğe bağlayan ve kayıt zamanını saklayan veritabanı kaydı.</summary>
public class Registration
{
    /// <summary>Etkinlik kimliğinden ayrı olan ve iptal isteğinde kullanılan kayıt kimliği.</summary>
    public int Id { get; set; }

    /// <summary>Katılımın hangi etkinliğe ait olduğunu belirleyen yabancı anahtar.</summary>
    public int EventId { get; set; }

    /// <summary>Kayıt olunan etkinliğe erişmek için kullanılan EF Core gezinme özelliği.</summary>
    public Event Event { get; set; } = null!;

    /// <summary>Kaydın sahibini belirleyen hesap yabancı anahtarı.</summary>
    public int AccountId { get; set; }

    /// <summary>Kayıt sahibinin hesap bilgilerine erişmek için kullanılan EF Core gezinme özelliği.</summary>
    public Account Account { get; set; } = null!;

    /// <summary>Kayıt nesnesi oluşturulurken atanan UTC zamanı.</summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
