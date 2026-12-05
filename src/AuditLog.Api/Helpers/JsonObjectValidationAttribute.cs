using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace AuditLog.Api.Helpers;

public class JsonObjectValidationAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not JsonElement jsonElement)
        {
            return false;
        }

        return jsonElement.ValueKind == JsonValueKind.Object;
    }
}