namespace BakeryPay.Mobile.Services;

// Permite compilar LoginViewModel en una prueba sin cámara.
// Devuelve null para representar una captura sin imagen.
public static class FacialCameraCapture
{
    public static Task<byte[]?> CaptureAsync() => Task.FromResult<byte[]?>(null);
}
