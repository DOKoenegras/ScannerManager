using Kodak.ScannerRestApi.Sdk.Services.KodakScanner;

namespace Kodak.ScannerRestApi.Sdk;

public interface IKodakScannerServiceFactory
{
    IKodakScannerService CreateKodakScannerService(Uri baseAddress);
}