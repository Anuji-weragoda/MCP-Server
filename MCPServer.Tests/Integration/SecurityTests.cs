using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MCPServer.Tests.Integration
{
    public class SecurityTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public SecurityTests(WebApplicationFactory<Program> factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task NoApiKey_Returns401()
        {
            var content = new StringContent("{\"timezoneId\":\"Pacific Standard Time\"}", Encoding.UTF8, "application/json");
            var res = await _client.PostAsync("/api/timezones/info", content);
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        }

        [Fact]
        public async Task InvalidApiKey_Returns401()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/timezones/info")
            {
                Content = new StringContent("{\"timezoneId\":\"Pacific Standard Time\"}", Encoding.UTF8, "application/json")
            };
            request.Headers.Add("X-API-Key", "invalid-key-123");

            var res = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        }

        [Fact]
        public async Task SqlInjectionAttempt_DoesNotReturn500()
        {
            var malicious = "'; DROP TABLE users; --";
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/timezones/info")
            {
                Content = new StringContent($"{{\"timezoneId\":\"{malicious}\"}}", Encoding.UTF8, "application/json")
            };
            request.Headers.Add("X-API-Key", "dev-api-key-12345");

            var res = await _client.SendAsync(request);
            // The server should not crash or return 500 when given illegal input
            Assert.NotEqual(HttpStatusCode.InternalServerError, res.StatusCode);
            // Prefer a 4xx validation error, but accept 2xx if handled safely
            Assert.True((int)res.StatusCode < 500, "Server returned 5xx for malicious input");
        }

        [Fact]
        public async Task OversizedPayload_DoesNotReturn500()
        {
            var large = new string('A', 20000);
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/timezones/info")
            {
                Content = new StringContent($"{{\"timezoneId\":\"{large}\"}}", Encoding.UTF8, "application/json")
            };
            request.Headers.Add("X-API-Key", "dev-api-key-12345");

            var res = await _client.SendAsync(request);
            Assert.NotEqual(HttpStatusCode.InternalServerError, res.StatusCode);
            Assert.True((int)res.StatusCode < 500, "Server returned 5xx for oversized payload");
        }

        [Fact]
        public async Task HealthEndpointAccessibleWithoutAuth()
        {
            var res = await _client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        }
    }
}
