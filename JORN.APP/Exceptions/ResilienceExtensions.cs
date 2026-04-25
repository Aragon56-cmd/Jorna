using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

namespace JORN.APP.Exceptions;
    public static class ResilienceExtensions {
         public static IServiceCollection AddResilienceConfiguration(this IServiceCollection services) {
                services.AddResiliencePipeline("api-protection", builder => {
                    builder.AddTimeout(new TimeoutStrategyOptions {
                        Timeout = TimeSpan.FromSeconds(10),
                    });
                    builder.AddRetry(new RetryStrategyOptions {
                        ShouldHandle = new PredicateBuilder().Handle<System.Exception>(),
                        MaxRetryAttempts = 2, 
                        Delay = TimeSpan.FromMilliseconds(500), 
                        BackoffType = DelayBackoffType.Linear, 
                        UseJitter = true 
                    });
                    
                    builder.AddCircuitBreaker(new CircuitBreakerStrategyOptions {
                        ShouldHandle = new PredicateBuilder().Handle<System.Exception>(),
                        FailureRatio = 0.5, 
                        SamplingDuration = TimeSpan.FromSeconds(30),
                        MinimumThroughput = 5,
                        BreakDuration = TimeSpan.FromSeconds(15)
                    });
                });
                return services;
            }
    }
