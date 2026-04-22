using System.Net;
using System.Text;
using FluentAssertions;
using GLMS.Web.Patterns.Strategy;
using Microsoft.Extensions.Configuration;
using Moq;
using Moq.Protected;

namespace GLMS.Tests.Strategy;

/*
ExchangeRateApiProviderTests
-> Tests how the real ExchangeRateApiProvider handles failures from the upstream HTTP API (Singhal, 2022)
-> HttpMessageHandler is mocked using Moq.Protected so the tests can return canned responses 
   and simulated network exceptions (Educationsmediagroup.com, 2020)
-> Proves that both payload level errors (the API replies "error") and transport level errors 
   (no response at all) surface as a single typed exception the caller can catch, rather than 
   raw HttpRequestException leaking out of the networking layer.
 */

public class ExchangeRateApiProviderTests
{
    // Helper which builds an HttpClient whose message handler returns a fixed response.
    private static HttpClient BuildClient(HttpResponseMessage response)
    {
        var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        return new HttpClient(handlerMock.Object);
    }


    // Helper which builds an HttpClient whose message handler throws to simulate a network failure.
    private static HttpClient BuildClientThatThrows(HttpRequestException exception)
    {
        var handlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(exception);

        return new HttpClient(handlerMock.Object);
    }

    // Helper which builds a tiny IConfiguration carrying only the two keys the provider reads.
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ExchangeRateApiKey"] = "test-key",
                ["ExchangeRateBaseUrl"] = "https://api.example.com/"
            })
            .Build();

    // TESTS

    // 1. When the API returns a JSON payload whose "result" field is not "success", the provider throws an InvalidOperationException.
    [Fact]
    public async Task GetRateAsync_ApiReturnsErrorResult_ThrowsInvalidOperation()
    {
        // Arrange: canned JSON body with result=error - what the real API sends for invalid keys / pairs
        const string body = """{"result":"error","base_code":"USD","target_code":"ZAR","conversion_rate":0}""";
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        // Arrange: wire the provider up with an HttpClient that always returns that response.
        var sut = new ExchangeRateApiProvider(BuildClient(response), BuildConfig());

        // Act: wrap the call so FluentAssertions can capture the expected throw.
        Func<Task> act = async () => await sut.GetRateAsync("USD", "ZAR");

        // Assert: the provider converts the error payload into an InvalidOperationException
        // with a descriptive message the caller can display.
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*non-success*");
    }

    // 2. When the HTTP call itself fails, the provider wraps the transport exception in an InvalidOperationException and keeps the inner exception for diagnostics.
    [Fact]
    public async Task GetRateAsync_HttpRequestException_WrapsInInvalidOperation()
    {
        // HttpClient whose handler throws — simulates DNS failure, timeout, connection refused, etc.
        var client = BuildClientThatThrows(new HttpRequestException("Network unreachable."));

        var sut = new ExchangeRateApiProvider(client, BuildConfig());

        // save the call so the expected throw can be inspected.
        Func<Task> act = async () => await sut.GetRateAsync("USD", "ZAR");

        // The raw network error is wrapped in an InvalidOperationException with a friendly message.
        var assertion = await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Failed to reach the exchange rate API*");

        // The original HttpRequestException is preserved on the InnerException for logs.
        assertion.Which.InnerException.Should().BeOfType<HttpRequestException>();
    }
}