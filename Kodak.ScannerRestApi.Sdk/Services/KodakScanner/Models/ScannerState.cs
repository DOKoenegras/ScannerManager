namespace Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

public enum ScannerState
{
    Unknown,
    Idle,
    InSession,
    Scanning,
    DoneScanning,
    Error
}