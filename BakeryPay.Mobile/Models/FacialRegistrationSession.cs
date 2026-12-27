namespace BakeryPay.Mobile.Models;

public sealed class FacialRegistrationSession : AuthSession
{
    public byte[]? FacialInterchangeRecord { get; set; }
}
