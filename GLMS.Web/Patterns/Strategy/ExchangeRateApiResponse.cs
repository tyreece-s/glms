using System.Text.Json.Serialization;

namespace GLMS.Web.Patterns.Strategy;

// DTO that maps the ExchangeRate-API JSON response to a C# object.
// -> Only contains the fields we actually need from the full API response.
// -> [JsonPropertyName] used to map JSON properties to C# properties with different names (e.g. base_code -> BaseCode).
// (Rick-Anderson, n.d.) (gewarren, 2025)

public class ExchangeRateApiResponse
{
    [JsonPropertyName("result")]
    public string Result { get; set; } = string.Empty; // success or error

    [JsonPropertyName("base_code")]
    public string BaseCode { get; set; } = string.Empty; // currency we are converting FROM e.g. "USD"

    [JsonPropertyName("target_code")]
    public string TargetCode { get; set; } = string.Empty; // currency we are converting TO e.g. "ZAR"

    [JsonPropertyName("conversion_rate")]
    public decimal ConversionRate { get; set; } // actual exchange rate e.g. 16.39 passed to conversion strategy
}

// References:
// - gewarren (2025). How to customize property names and values with System.Text.Json - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/customize-properties [Accessed 18 Apr. 2026].
// - Rick-Anderson (n.d.). Create Data Transfer Objects (DTOs). [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/web-api/overview/data/using-web-api-with-entity-framework/part-5 [Accessed 17 Apr. 2026].