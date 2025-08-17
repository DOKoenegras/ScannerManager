namespace Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

public class ScanMetadata
{
    public required int ImageNum { get; set; }
    public required int SheetNum { get; set; }
    public required PaperSource PaperSource { get; set; }
    public required int ImageSize { get; set; }
    public required int ImageWidth { get; set; }
    public required int ImageHeight { get; set; }
    public required int XResolution { get; set; }
    public required int YResolution { get; set; }
    public required int BitDepth { get; set; }
}