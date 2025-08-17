using Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

namespace Kodak.ScannerRestApi.Sdk;

public record KodakScannerOptions(
    Uri? ScannerAddress = null,
    string? Name = null,
    int Dpi = 300,
    ScanSide ScanSide = ScanSide.Duplex,
    ColorMode ColorMode = ColorMode.Color,
    bool SkipBlankPages = true
);