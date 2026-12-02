namespace SetupBuilder.Core.Payload;

/// <summary>Payload paketleme/açma sırasında oluşan, kullanıcıya gösterilebilir hata.</summary>
public sealed class PayloadException : Exception
{
    public PayloadException(string message) : base(message) { }
    public PayloadException(string message, Exception inner) : base(message, inner) { }
}
