using System.Net;
using System.Text;
using FluentAssertions;
using MantisMcpServer.Services;
using Polly;

namespace MantisMcpServer.Tests
{
    public class MantisRestClientTests
    {
        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, string?, HttpResponseMessage> _handler;

            public StubHttpMessageHandler(Func<HttpRequestMessage, string?, HttpResponseMessage> handler)
            {
                _handler = handler;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string? body = request.Content != null
                    ? await request.Content.ReadAsStringAsync(cancellationToken)
                    : null;
                return _handler(request, body);
            }
        }

        [Fact]
        public async Task AddNoteWithAttachmentsAsync_ShouldPostExpectedPayloadAndReturnNoteId()
        {
            // Arrange
            HttpRequestMessage? capturedReq = null;
            string? capturedBody = null;
            var handler = new StubHttpMessageHandler((req, body) =>
            {
                capturedReq = req;
                capturedBody = body;
                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = new StringContent("{\"note\":{\"id\":726112}}", Encoding.UTF8, "application/json")
                };
            });

            var client = new MantisRestClient(
                "https://mantis.example.com/",
                "secret-token",
                new HttpClient(handler),
                ResiliencePipeline.Empty);

            var files = new[] { new RestAttachmentFile("test.txt", Encoding.UTF8.GetBytes("abc")) };

            // Act
            var noteId = await client.AddNoteWithAttachmentsAsync(123, "Hello", true, files);

            // Assert
            noteId.Should().Be("726112");
            capturedReq!.Method.Should().Be(HttpMethod.Post);
            capturedReq.RequestUri!.ToString().Should().Be("https://mantis.example.com/api/rest/issues/123/notes");
            capturedReq.Headers.GetValues("Authorization").Should().ContainSingle("secret-token");
            capturedBody.Should().Contain("\"text\":\"Hello\"");
            capturedBody.Should().Contain("\"name\":\"private\"");
            capturedBody.Should().Contain("\"name\":\"test.txt\"");
        }

        [Fact]
        public async Task AddMonitorsAsync_ShouldPostUsersArray()
        {
            // Arrange
            string? capturedBody = null;
            var handler = new StubHttpMessageHandler((req, body) =>
            {
                capturedBody = body;
                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = new StringContent("{}", Encoding.UTF8, "application/json")
                };
            });

            var client = new MantisRestClient(
                "https://mantis.example.com",
                "secret-token",
                new HttpClient(handler),
                ResiliencePipeline.Empty);

            // Act
            await client.AddMonitorsAsync(123, new[] { "eduardoalba" });

            // Assert
            capturedBody.Should().Contain("\"name\":\"eduardoalba\"");
        }

        [Fact]
        public async Task RemoveMonitorAsync_ShouldThrowInvalidOperationException_When404Returned()
        {
            // Arrange
            var handler = new StubHttpMessageHandler((req, body) =>
                new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent("{\"message\":\"Not found\"}", Encoding.UTF8, "application/json")
                });

            var client = new MantisRestClient(
                "https://mantis.example.com",
                "secret-token",
                new HttpClient(handler),
                ResiliencePipeline.Empty);

            // Act
            var act = () => client.RemoveMonitorAsync(123, "eduardoalba");

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*404*");
        }
    }
}
