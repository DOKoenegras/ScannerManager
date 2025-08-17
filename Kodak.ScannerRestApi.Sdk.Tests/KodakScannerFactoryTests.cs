using FluentAssertions;
using Kodak.ScannerRestApi.Sdk.Services.KodakScanner;
using Microsoft.Extensions.DependencyInjection;

namespace Kodak.ScannerRestApi.Sdk.Tests;

public class KodakScannerFactoryTests
{
    [Fact]
    public void ShouldConfigureHttpClient()
    {
        // arrange
        var configured = false;

        var serviceCollection = new ServiceCollection();
        serviceCollection.UseKodakScanner();
        serviceCollection.AddHttpClient<IKodakScannerService>(_ => configured = true);

        var serviceProvider = serviceCollection.BuildServiceProvider();

        var factory = serviceProvider.GetRequiredService<IKodakScannerServiceFactory>();

        // act
        var scannerService = factory.CreateKodakScannerService(new Uri("http://abc"));

        // assert
        scannerService.Should().NotBeNull();
        configured.Should().BeTrue();
    }
}