// book/samples/Chapter-04/ArchitecturePatternsToolkit/tests/ArchitecturePatternsToolkit.IntegrationTests/ApiEndpointTests.cs
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ArchitecturePatternsToolkit.IntegrationTests;

/// <summary>
/// Executes the real composition root through WebApplicationFactory. These
/// tests are the contract that the sample actually runs, not just compiles.
/// </summary>
[TestClass]
public class ApiEndpointTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [TestInitialize]
    public void Initialize()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [TestCleanup]
    public void Cleanup()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [TestMethod]
    public async Task Health_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("Healthy", (await response.Content.ReadAsStringAsync()).Trim());
    }

    [TestMethod]
    public async Task Root_ReturnsSampleMetadata()
    {
        var response = await _client.GetAsync("/");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.AreEqual("ArchitecturePatternsToolkit", document.RootElement.GetProperty("name").GetString());
    }

    [TestMethod]
    public async Task PostOrder_ThenGetOrder_ReturnsSubmittedOrder()
    {
        var productId = Guid.NewGuid();
        var payload = new
        {
            customerId = Guid.NewGuid(),
            items = new[]
            {
                new { productId, quantity = 2, unitPrice = 25.00m, currency = "USD" }
            }
        };

        var postResponse = await _client.PostAsJsonAsync("/orders", payload);

        Assert.AreEqual(HttpStatusCode.Created, postResponse.StatusCode);
        using var created = JsonDocument.Parse(await postResponse.Content.ReadAsStringAsync());
        var orderId = created.RootElement.GetProperty("orderId").GetGuid();

        var getResponse = await _client.GetAsync($"/orders/{orderId}");

        Assert.AreEqual(HttpStatusCode.OK, getResponse.StatusCode);
        using var order = JsonDocument.Parse(await getResponse.Content.ReadAsStringAsync());
        Assert.AreEqual("Submitted", order.RootElement.GetProperty("status").GetString());
        Assert.AreEqual(50.00m, order.RootElement.GetProperty("totalAmount").GetDecimal());
        Assert.AreEqual("USD", order.RootElement.GetProperty("currency").GetString());
        Assert.AreEqual(1, order.RootElement.GetProperty("itemCount").GetInt32());
    }

    [TestMethod]
    public async Task GetOrder_UnknownId_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/orders/{Guid.NewGuid()}");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task PostOrder_EmptyItems_ReturnsBadRequestProblemDetails()
    {
        var payload = new { customerId = Guid.NewGuid(), items = Array.Empty<object>() };

        var response = await _client.PostAsJsonAsync("/orders", payload);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.AreEqual(400, problem.RootElement.GetProperty("status").GetInt32());
        Assert.AreEqual("Validation failed", problem.RootElement.GetProperty("title").GetString());
    }

    [TestMethod]
    public async Task PostOrder_NonPositiveQuantity_ReturnsBadRequest()
    {
        var payload = new
        {
            customerId = Guid.NewGuid(),
            items = new[]
            {
                new { productId = Guid.NewGuid(), quantity = 0, unitPrice = 10.00m, currency = "USD" }
            }
        };

        var response = await _client.PostAsJsonAsync("/orders", payload);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task PostOrder_OutOfStock_ReturnsConflict()
    {
        var payload = new
        {
            customerId = Guid.NewGuid(),
            items = new[]
            {
                new { productId = Guid.NewGuid(), quantity = 1000, unitPrice = 10.00m, currency = "USD" }
            }
        };

        var response = await _client.PostAsJsonAsync("/orders", payload);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
    }
}
