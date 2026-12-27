using BakeryPay.Mobile.Models;

namespace BakeryPay.Mobile.Services;

// Expone las operaciones de autenticación que llaman los ViewModels.
// Cada prueba configura la respuesta que necesita sin enviar solicitudes HTTP.
public class AuthApiService
{
    public virtual Task<ApiEnvelope<AuthSession>?> RegisterCashierAsync(
        string firstName,
        string lastName,
        string identificationNumber,
        string email,
        string phone,
        string password,
        string confirmPassword,
        bool acceptPolicies) => Task.FromResult<ApiEnvelope<AuthSession>?>(null);

    public virtual Task<ApiEnvelope<AuthSession>?> LoginAsync(string email, string password) =>
        Task.FromResult<ApiEnvelope<AuthSession>?>(null);

    public virtual Task<ApiEnvelope<AuthSession>?> BiometricLoginAsync(string email, string deviceId, string deviceSecret, int biometricType) =>
        Task.FromResult<ApiEnvelope<AuthSession>?>(null);

    public virtual Task<ApiEnvelope<AuthSession>?> FacialLoginAsync(string email, string imageBase64) =>
        Task.FromResult<ApiEnvelope<AuthSession>?>(null);

    public virtual Task<ApiEnvelope<AuthSession>?> ChangePasswordAsync(
        string currentPassword,
        string newPassword,
        string confirmNewPassword) => Task.FromResult<ApiEnvelope<AuthSession>?>(null);
}

// Sustituye el almacenamiento seguro del teléfono. Las pruebas capturan la
// sesión recibida por SaveSessionAsync para verificar qué datos se guardaron.
public class SessionStorageService
{
    public virtual Task SaveSessionAsync(AuthSession session) => Task.CompletedTask;
}

// Sustituye el servicio que obtiene el identificador y el secreto del dispositivo.
// Así se puede crear LoginViewModel sin acceder al almacenamiento de Android.
public class DeviceInstallationService
{
    public virtual Task<string> GetOrCreateDeviceIdAsync() => Task.FromResult(string.Empty);
    public virtual Task<string> GetOrCreateDeviceSecretAsync() => Task.FromResult(string.Empty);
}
