using Kodak.ScannerRestApi.Sdk.Services.KodakScanner;

namespace Kodak.ScannerRestApi.Sdk;

public class KodakScannerServiceServiceFactory(IHttpClientFactory httpClientFactory) : IKodakScannerServiceFactory
{
    /// <summary>
    /// Creates an instance of the KodakScannerService.
    /// </summary>
    /// <param name="baseAddress">The base URL of the Kodak Scanner REST API.</param>
    /// <returns>An instance of IKodakScannerService.</returns>
    public IKodakScannerService CreateKodakScannerService(Uri baseAddress)
    {
        var httpClient = httpClientFactory.CreateClient(nameof(IKodakScannerService));

        httpClient.BaseAddress = baseAddress;

        return new KodakScannerService(httpClient);
    }
}