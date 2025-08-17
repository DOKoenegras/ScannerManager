using Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

namespace Kodak.ScannerRestApi.Sdk;

public interface IKodakScannerConfiguration
{
    Uri? ScannerAddress { get; }
    string? Name { get; }
    int? Dpi { get; }
    ScanSide? ScanSide { get; }
    ColorMode? ColorMode { get; }
    bool? SkipBlankPages { get; }
}