namespace BakeryPay.Mobile.Models;

public sealed class SyntheticFingerprintExport
{
    public Guid Id { get; set; }
    public byte[] RecordBytes { get; set; } = [];
}
