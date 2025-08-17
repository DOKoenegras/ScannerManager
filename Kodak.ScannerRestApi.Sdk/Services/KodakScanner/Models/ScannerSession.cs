namespace Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

public class ScannerSession
{
    public required ScannerSessionStatus Status { get; set; }
    public required ScannerSessionConfiguration Configuration { get; set; }

    public class ScannerSessionStatus
    {
        public required int NumImagesStored { get; set; }
        public required ScannerState State { get; set; }
        public required int ErrorNum { get; set; }
        public required string? LastError { get; set; }
        public required bool PaperDetected { get; set; }
    }

    public class ScannerSessionConfiguration
    {
        public required int DPI { get; set; }
        public required ScanSide ScanSide { get; set; }
        public required ColorMode ColorMode { get; set; }
        public required bool SkipBlankPages { get; set; }
    }
}