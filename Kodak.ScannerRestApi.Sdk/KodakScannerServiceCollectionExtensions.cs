using System.Net;
using System.Net.Http.Headers;
using Kodak.ScannerRestApi.Sdk.Services.KodakScanner;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using IServiceCollection = Microsoft.Extensions.DependencyInjection.IServiceCollection;

namespace Kodak.ScannerRestApi.Sdk;

public static class KodakScannerServiceCollectionExtensions
{
    public static IServiceCollection UseKodakScanner(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddSingleton<IKodakScannerFactory, KodakScannerFactory>();
        serviceCollection.AddSingleton<IKodakScannerServiceFactory, KodakScannerServiceServiceFactory>();

        serviceCollection.AddHttpClient<IKodakScannerService>(client =>
                {
                    client.DefaultRequestHeaders.Accept.Add(
                        new MediaTypeWithQualityHeaderValue("application/json")
                    );
                }
            )
            .AddResilienceHandler("scanner-retry",
                builder =>
                {
                    builder.AddRetry(new HttpRetryStrategyOptions
                        {
                            BackoffType = DelayBackoffType.Constant,
                            MaxRetryAttempts = 30,
                            Delay = TimeSpan.FromSeconds(2),
                            ShouldHandle = args => args.Outcome switch
                            {
                                {
                                    Result.StatusCode: HttpStatusCode.RequestTimeout
                                } => PredicateResult.True(), // 408 error means the scanner is waking.
                                { Exception: HttpRequestException } => PredicateResult.True(),
                                _ => PredicateResult.False()
                            }
                        }
                    );
                }
            );

        return serviceCollection;
    }
}