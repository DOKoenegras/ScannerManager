namespace Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

public record SessionId(string Value)
{
    public override string ToString() => Value;
}