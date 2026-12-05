namespace Application.Common.Security;

/// <summary>Marks a request whose payload must never be written to logs.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class SensitiveRequestAttribute : Attribute
{
    public static object Redact(object request) =>
        Attribute.IsDefined(request.GetType(), typeof(SensitiveRequestAttribute)) ? "[redacted]" : request;
}
