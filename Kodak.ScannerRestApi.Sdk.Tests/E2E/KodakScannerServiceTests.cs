using FluentAssertions;
using Kodak.ScannerRestApi.Sdk.Services.KodakScanner;
using Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;
using Microsoft.Extensions.DependencyInjection;
using ScannerState = Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models.ScannerState;

namespace Kodak.ScannerRestApi.Sdk.Tests.E2E;

[Collection("Non-Parallel Collection")]
public class KodakScannerServiceTests
{
    private readonly IKodakScannerService _kodakScannerService;
    private SessionId? _sessionId;

    public KodakScannerServiceTests()
    {
        _kodakScannerService = CreateKodakScannerService();
    }

    [Fact]
    public async Task GetCapabilitiesShouldNotFail()
    {
        await _kodakScannerService.GetCapabilities();
    }


    [Fact]
    public async Task GetImageShouldNotFail()
    {
        try
        {
            // arrange
            _sessionId = await _kodakScannerService.StartSession("Start scan test");

            await _kodakScannerService.SetConfig(_sessionId,
                new ScannerConfig(200, ScanSide.Duplex, ColorMode.Gray, false),
                CancellationToken.None
            );

            await _kodakScannerService.StartScan(_sessionId);

            while (true)
            {
                var state = await _kodakScannerService.GetSession(_sessionId);

                if (state.Status.State is ScannerState.Error or ScannerState.Unknown)
                {
                    throw new Exception("An error occured");
                }

                if (state.Status.State is ScannerState.DoneScanning)
                {
                    break;
                }

                Thread.Sleep(1000);
            }

            // act
            var data = await _kodakScannerService.GetImage(_sessionId, 1);

            // assert
            data.Should().NotBeNull();
        }
        finally
        {
            await CleanupAsync();
        }
    }

    [Fact]
    public async Task GetMetadataShouldNotFail()
    {
        try
        {
            // arrange
            _sessionId = await _kodakScannerService.StartSession("Get metadata test");

            await _kodakScannerService.SetConfig(_sessionId,
                new ScannerConfig(200, ScanSide.Duplex, ColorMode.Gray, false)
            );

            await _kodakScannerService.StartScan(_sessionId);

            while (true)
            {
                var state = await _kodakScannerService.GetSession(_sessionId);

                if (state.Status.State is ScannerState.Error or ScannerState.Unknown)
                {
                    throw new Exception("An error occured");
                }

                if (state.Status.State is ScannerState.DoneScanning)
                {
                    break;
                }

                Thread.Sleep(1000);
            }

            // act
            var data = await _kodakScannerService.GetMetadata(_sessionId, 1);

            // assert
            data.Should().NotBeNull();
        }
        finally
        {
            await CleanupAsync();
        }
    }


    [Fact]
    public async Task GetSessionShouldNotFail()
    {
        try
        {
            // arrange
            _sessionId = await _kodakScannerService.StartSession("Stop test");

            // act
            var result = await _kodakScannerService.GetSession(_sessionId);

            // assert
            result.Should().NotBeNull();
        }
        finally
        {
            await CleanupAsync();
        }
    }

    [Fact]
    public async Task GetStatusShouldNotFail()
    {
        await _kodakScannerService.GetStatus();
    }


    [Fact]
    public async Task SetConfigShouldNotFail()
    {
        try
        {
            // arrange
            var scannerConfig = new ScannerConfig(200, ScanSide.Simplex, ColorMode.Gray, true);
            _sessionId = await _kodakScannerService.StartSession("Set config test");

            // act
            await _kodakScannerService.SetConfig(_sessionId, scannerConfig);

            // assert
            var session = await _kodakScannerService.GetSession(_sessionId);

            session.Should().NotBeNull();
            session.Configuration.Should()
                .BeEquivalentTo(new ScannerSession.ScannerSessionConfiguration
                    {
                        DPI = scannerConfig.DPI, ScanSide = scannerConfig.ScanSide, ColorMode = scannerConfig.ColorMode, SkipBlankPages = scannerConfig.SkipBlankPages
                    }
                );
        }
        finally
        {
            await CleanupAsync();
        }
    }

    [Fact]
    public async Task StartScanShouldNotFail()
    {
        try
        {
            // arrange
            _sessionId = await _kodakScannerService.StartSession("Start scan test");

            // act
            await _kodakScannerService.StartScan(_sessionId);
        }
        finally
        {
            await CleanupAsync();
        }
    }

    [Fact]
    public async Task StartSessionShouldNotFail()
    {
        try
        {
            _sessionId = await _kodakScannerService.StartSession("Start test");
        }
        finally
        {
            await CleanupAsync();
        }
    }

    [Fact]
    public async Task StopSessionShouldNotFail()
    {
        try
        {
            // arrange
            _sessionId = await _kodakScannerService.StartSession("Stop test");

            // act
            await _kodakScannerService.StopSession(_sessionId);
        }
        finally
        {
            await CleanupAsync();
        }
    }

    private IKodakScannerService CreateKodakScannerService()
    {
        var serviceContainer = CreateServiceProvider();

        var factory = serviceContainer.GetRequiredService<IKodakScannerServiceFactory>();

        return factory.CreateKodakScannerService(new Uri("http://192.168.1.21"));
    }

    private static ServiceProvider CreateServiceProvider()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.UseKodakScanner();

        return serviceCollection.BuildServiceProvider();
    }


    private async Task CleanupAsync()
    {
        if (_sessionId is not null)
        {
            try
            {
                await _kodakScannerService.StopSession(_sessionId);
            }
            catch
            {
                // Log or suppress cleanup errors if necessary
            }
        }
    }
}