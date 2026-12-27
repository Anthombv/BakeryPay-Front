namespace BakeryPay.Mobile.Services.Biometric;

// Recibe las llamadas de registro biométrico de LoginViewModel sin usar
// el registro de Android, que solo está disponible en el dispositivo.
internal static class BiometricEvaluationLog
{
    public static void Write(string eventName, params (string Key, object? Value)[] values)
    {
    }
}
