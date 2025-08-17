namespace Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

public record ScannerConfig(int DPI, ScanSide ScanSide, ColorMode ColorMode, bool SkipBlankPages);