namespace Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

public class ScannerCapabilities
{
    public required IList<int> DPI { get; set; }
    public required IList<ScanSide> ScanSide { get; set; }
    public required IList<bool> SkipBlankPages { get; set; }
    public required IList<ColorMode> ColorMode { get; set; }
    public required IList<ScannerState> State { get; set; }
}