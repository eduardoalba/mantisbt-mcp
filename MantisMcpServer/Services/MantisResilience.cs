using System.ServiceModel;
using Polly;
using Polly.Retry;

namespace MantisMcpServer.Services
{
    public static class MantisResilience
    {
        public static ResiliencePipeline CreateDefaultPipeline(int maxRetries = 3, TimeSpan? baseDelay = null)
        {
            return new ResiliencePipelineBuilder()
                .AddRetry(new RetryStrategyOptions
                {
                    MaxRetryAttempts = maxRetries,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    Delay = baseDelay ?? TimeSpan.FromMilliseconds(300),
                    ShouldHandle = new PredicateBuilder()
                        .Handle<HttpRequestException>()
                        .Handle<TimeoutException>()
                        .Handle<CommunicationException>(ex => ex is not FaultException)
                })
                .Build();
        }
    }
}
