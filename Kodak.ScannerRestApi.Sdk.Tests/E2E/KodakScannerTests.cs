using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Kodak.ScannerRestApi.Sdk.Tests.E2E;

[Collection("Non-Parallel Collection")]
public class KodakScannerTests
{
    [Fact]
    public async Task StartScan()
    {
        var sp = Init();
        var factory = sp.GetRequiredService<IKodakScannerFactory>();
        var scanner = factory.CreateKodakScanner(new KodakScannerOptions(new Uri("http://192.168.1.21")));
        var operation = await scanner.Start(new StartScanOptions());

        // act
        var result = await operation.WaitUntilCompleted();

        // assert
        result.Should().NotBeNull();
    }

    private IServiceProvider Init()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.UseKodakScanner();

        return serviceCollection.BuildServiceProvider();
    }
}