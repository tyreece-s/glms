using System.Text.Json.Serialization;

namespace GLMS.Web.Patterns.Strategy;

/*
ExchangeRateApiResponse:
-> DTO that maps the ExchangeRateAPI JSON response fields needed to a C# object (Rick-Anderson, n.d.).
-> [JsonPropertyName] maps snake_case JSON fields to PascalCase C# properties (gewarren, 2025).
*/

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