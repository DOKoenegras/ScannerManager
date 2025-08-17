namespace Kodak.ScannerRestApi.Sdk;

public interface IKodakScannerFactory
{
    IKodakScanner CreateKodakScanner(KodakScannerOptions options);
}