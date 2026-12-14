using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Polly;

namespace MantisMcpServer.Services
{
    public record RestAttachmentFile(string Name, byte[] Content);

    public interface IMantisRestClient
    {
        Task<string> AddNoteWithAttachmentsAsync(
            int issueId,
            string text,
            bool isPrivate,
            IReadOnlyList<RestAttachmentFile> files,
            CancellationToken cancellationToken = default);

        Task AddMonitorsAsync(
            int issueId,
            IReadOnlyList<string> usernames,
            CancellationToken cancellationToken = default);

        Task RemoveMonitorAsync(
            int issueId,
            string username,
            CancellationToken cancellationToken = default);
    }

    public class MantisRestClient : IMantisRestClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;
        private readonly string _token;
        private readonly ResiliencePipeline _pipeline;

        public MantisRestClient(string baseUrl, string token, HttpClient? httpClient = null, ResiliencePipeline? pipeline = null)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _token = token;
            _httpClient = httpClient ?? new HttpClient();
            _pipeline = pipeline ?? MantisResilience.CreateDefaultPipeline();
        }

        public async Task<string> AddNoteWithAttachmentsAsync(
            int issueId,
            string text,
            bool isPrivate,
            IReadOnlyList<RestAttachmentFile> files,
            CancellationToken cancellationToken = default)
        {
            var endpoint = $"{_baseUrl}/api/rest/issues/{issueId}/notes";
            var payload = new
            {
                text,
                view_state = new { name = isPrivate ? "private" : "public" },
                files = files.Select(f => new
                {
                    name = f.Name,
                    content = Convert.ToBase64String(f.Content)
                }).ToArray()
            };

            var json = JsonSerializer.Serialize(payload);
            var responseBody = await SendRestRequestAsync(HttpMethod.Post, endpoint, json, cancellationToken);
            return ExtractNoteId(responseBody);
        }

        public async Task AddMonitorsAsync(
            int issueId,
            IReadOnlyList<string> usernames,
            CancellationToken cancellationToken = default)
        {
            var endpoint = $"{_baseUrl}/api/rest/issues/{issueId}/monitors";
            var payload = new
            {
                users = usernames.Select(u => new { name = u }).ToArray()
            };
            await SendRestRequestAsync(HttpMethod.Post, endpoint, JsonSerializer.Serialize(payload), cancellationToken);
        }

        public async Task RemoveMonitorAsync(
            int issueId,
            string username,
            CancellationToken cancellationToken = default)
        {
            var endpoint = $"{_baseUrl}/api/rest/issues/{issueId}/monitors/{Uri.EscapeDataString(username)}";
            await SendRestRequestAsync(HttpMethod.Delete, endpoint, null, cancellationToken);
        }

        private async Task<string> SendRestRequestAsync(
            HttpMethod method,
            string endpoint,
            string? jsonBody,
            CancellationToken cancellationToken)
        {
            return await _pipeline.ExecuteAsync(async ct =>
            {
                using var request = new HttpRequestMessage(method, endpoint);
                request.Headers.TryAddWithoutValidation("Authorization", _token);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                if (jsonBody != null)
                {
                    request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                }

                using var response = await _httpClient.SendAsync(request, ct);
                var body = await response.Content.ReadAsStringAsync(ct);

                if ((int)response.StatusCode >= 500)
                {
                    throw new HttpRequestException($"MantisBT REST API transient error {(int)response.StatusCode}: {body}");
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(
                        $"MantisBT REST API returned {(int)response.StatusCode} ({response.ReasonPhrase}) for '{endpoint}'. " +
                        $"Ensure REST API is enabled on your MantisBT instance. Response: {body}");
                }

                return body;
            }, cancellationToken);
        }

        private static string ExtractNoteId(string responseBody)
        {
            if (string.IsNullOrWhiteSpace(responseBody))
            {
                return "unknown";
            }

            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                if (doc.RootElement.TryGetProperty("note", out var noteEl) &&
                    noteEl.TryGetProperty("id", out var idEl))
                {
                    return idEl.ToString();
                }
                if (doc.RootElement.TryGetProperty("id", out var rootIdEl))
                {
                    return rootIdEl.ToString();
                }
            }
            catch (JsonException)
            {
                // Ignore parse error; return unknown so caller still knows the POST succeeded.
            }

            return "unknown";
        }
    }
}
