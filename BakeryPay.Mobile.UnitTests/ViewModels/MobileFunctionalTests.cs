using BakeryPay.Mobile;
using BakeryPay.Mobile.Models;
using BakeryPay.Mobile.Services;
using BakeryPay.Mobile.Services.Biometric;
using BakeryPay.Mobile.ViewModels;
using System.Reflection;
using Xunit;

namespace BakeryPay.Mobile.FunctionalTests.ViewModels;

[Collection("MAUI Shell")]
public class SuccessfulLoginFunctionalTests
{
    // Simula que la API acepta las credenciales y ejecuta el inicio de sesión del ViewModel.
    // Comprueba que la sesión se guarda y se actualiza la navegación de la app.
    [Fact(DisplayName = "Ingresar con correo y clave abre el sistema")]
    [Trait("Tipo", "Funcional")]
    public async Task Login_ShouldOpenApplication_WhenCredentialsAreCorrect()
    {
        var api = new FakeAuthApiService();
        var storage = new FakeSessionStorageService();
        var shell = new AppShell();
        Shell.Current = shell;

        // Entrada: los valores que la cajera escribe en la pantalla.
        var viewModel = CreateViewModel(api, storage);
        viewModel.Email = "cajera@correo.com";
        viewModel.Password = "Clave1234";

        // Respuesta simulada: AuthSession representa la sesión devuelta por la API.
        // Se configura antes de ejecutar el flujo para que el servicio falso sepa qué devolver.
        var session = new AuthSession
        {
            Token = "token-prueba",
            Email = "cajera@correo.com",
            FullName = "Ana Perez",
            Role = "Cashier"
        };
        var response = new ApiEnvelope<AuthSession>
        {
            Success = true,
            Message = "Inicio de sesion exitoso.",
            Data = session
        };
        api.Response = response;

        // Acción: ejecuta la lógica que normalmente invoca el botón del formulario.
        await RunAsync(viewModel, "LoginAsync");

        // Verificación: comprueba la llamada, la respuesta, la sesión y la navegación.
        Assert.True(api.LoginCalls == 1, $"Se esperaba enviar el inicio de sesión una vez. Solicitudes: {api.LoginCalls}. Mensaje de la pantalla: {viewModel.Message}");
        MobileFlowAssertions.AssertAccepted("inicio de sesión", response, viewModel.Message);
        Assert.True(ReferenceEquals(session, storage.SavedSession), "Se esperaba guardar la sesión que devolvió la API simulada.");
        Assert.True(shell.RefreshNavigationCalls == 1, $"Se esperaba actualizar la navegación una vez. Actualizaciones: {shell.RefreshNavigationCalls}.");
    }

    private static LoginViewModel CreateViewModel(AuthApiService api, SessionStorageService storage) =>
        new(api, storage, new FakeDeviceInstallationService(), new FakeBiometricService());

    private static async Task RunAsync(LoginViewModel viewModel, string methodName)
    {
        var method = typeof(LoginViewModel).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)!;
        await (Task)method.Invoke(viewModel, null)!;
    }

    private sealed class FakeAuthApiService : AuthApiService
    {
        public ApiEnvelope<AuthSession>? Response { get; set; }
        public int LoginCalls { get; private set; }

        public override Task<ApiEnvelope<AuthSession>?> LoginAsync(string email, string password)
        {
            LoginCalls++;
            return Task.FromResult(Response);
        }
    }

    private sealed class FakeSessionStorageService : SessionStorageService
    {
        public AuthSession? SavedSession { get; private set; }
        public override Task SaveSessionAsync(AuthSession session)
        {
            SavedSession = session;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeDeviceInstallationService : DeviceInstallationService
    {
        public override Task<string> GetOrCreateDeviceIdAsync() => Task.FromResult("telefono-prueba");
    }

    private sealed class FakeBiometricService : IBiometricService
    {
        public Task<BiometricAvailability> GetAvailabilityAsync() => Task.FromResult(new BiometricAvailability());
        public Task<bool> IsAvailableAsync() => Task.FromResult(false);
        public Task<BiometricResult> AuthenticateAsync(string title, string subtitle) => Task.FromResult(new BiometricResult());
    }
}

[Collection("MAUI Shell")]
public class CashierRegistrationFunctionalTests
{
    // Completa los datos de la cajera y simula una respuesta exitosa al registrarla.
    // Comprueba que se llama a la API una vez, se guarda la sesión y se actualiza la navegación.
    [Fact(DisplayName = "Registrar cajera guarda la sesion y abre el sistema")]
    [Trait("Tipo", "Funcional")]
    public async Task Registration_ShouldOpenApplication_WhenInformationIsComplete()
    {
        var api = new FakeAuthApiService();
        var storage = new FakeSessionStorageService();
        var shell = new AppShell();
        Shell.Current = shell;

        // Entrada: los datos que la nueva cajera escribe en el formulario.
        var viewModel = new RegisterCashierViewModel(api, storage)
        {
            FirstName = "Maria",
            LastName = "Lopez",
            IdentificationNumber = "1712345678",
            Email = "nueva.cajera@correo.com",
            Phone = "0991234567",
            Password = "Clave1234",
            ConfirmPassword = "Clave1234",
            AcceptPolicies = true
        };

        // Respuesta simulada: AuthSession representa la sesión devuelta por la API.
        // Se configura antes de ejecutar el flujo para que el servicio falso sepa qué devolver.
        var session = new AuthSession
        {
            Token = "token-registro",
            Email = "nueva.cajera@correo.com",
            FullName = "Maria Lopez",
            Role = "Cashier"
        };
        var response = new ApiEnvelope<AuthSession>
        {
            Success = true,
            Message = "Cuenta de cajera creada correctamente.",
            Data = session
        };
        api.Response = response;

        // Acción: ejecuta la lógica que normalmente invoca el botón del formulario.
        await RunAsync(viewModel);

        // Verificación: comprueba la llamada, la respuesta, la sesión y la navegación.
        Assert.True(api.RegisterCalls == 1, $"Se esperaba enviar el registro de cajera una vez. Solicitudes: {api.RegisterCalls}. Mensaje de la pantalla: {viewModel.Message}");
        MobileFlowAssertions.AssertAccepted("registro de cajera", response, viewModel.Message);
        Assert.True(ReferenceEquals(session, storage.SavedSession), "Se esperaba guardar la sesión que devolvió la API simulada.");
        Assert.True(shell.RefreshNavigationCalls == 1, $"Se esperaba actualizar la navegación una vez. Actualizaciones: {shell.RefreshNavigationCalls}.");
    }

    private static async Task RunAsync(RegisterCashierViewModel viewModel)
    {
        var method = typeof(RegisterCashierViewModel).GetMethod("RegisterAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await (Task)method.Invoke(viewModel, null)!;
    }

    private sealed class FakeAuthApiService : AuthApiService
    {
        public ApiEnvelope<AuthSession>? Response { get; set; }
        public int RegisterCalls { get; private set; }

        public override Task<ApiEnvelope<AuthSession>?> RegisterCashierAsync(
            string firstName,
            string lastName,
            string identificationNumber,
            string email,
            string phone,
            string password,
            string confirmPassword,
            bool acceptPolicies)
        {
            RegisterCalls++;
            return Task.FromResult(Response);
        }
    }

    private sealed class FakeSessionStorageService : SessionStorageService
    {
        public AuthSession? SavedSession { get; private set; }
        public override Task SaveSessionAsync(AuthSession session)
        {
            SavedSession = session;
            return Task.CompletedTask;
        }
    }
}

[Collection("MAUI Shell")]
public class PasswordChangeFunctionalTests
{
    // Simula que la API acepta el cambio de clave y devuelve la sesión actualizada.
    // Comprueba que se llama a la API una vez, se guarda la sesión actualizada y se refresca la navegación.
    [Fact(DisplayName = "Cambiar clave guarda la sesion actualizada")]
    [Trait("Tipo", "Funcional")]
    public async Task PasswordChange_ShouldSaveUpdatedSession()
    {
        var api = new FakeAuthApiService();
        var storage = new FakeSessionStorageService();
        var shell = new AppShell();
        Shell.Current = shell;

        // Entrada: la clave actual y la nueva clave escrita dos veces.
        var viewModel = new ChangePasswordViewModel(api, storage)
        {
            CurrentPassword = "ClaveAnterior1",
            NewPassword = "ClaveNueva123",
            ConfirmNewPassword = "ClaveNueva123"
        };

        // Respuesta simulada: AuthSession representa la sesión devuelta por la API.
        // Se configura antes de ejecutar el flujo para que el servicio falso sepa qué devolver.
        var updatedSession = new AuthSession
        {
            Token = "token-actualizado",
            Email = "cajera@correo.com",
            FullName = "Ana Perez",
            Role = "Cashier",
            MustChangePassword = false
        };
        var response = new ApiEnvelope<AuthSession>
        {
            Success = true,
            Message = "Clave actualizada correctamente.",
            Data = updatedSession
        };
        api.Response = response;

        // Acción: ejecuta la lógica que normalmente invoca el botón del formulario.
        await RunAsync(viewModel);

        // Verificación: comprueba la llamada, la respuesta, la sesión y la navegación.
        Assert.True(api.ChangeCalls == 1, $"Se esperaba solicitar el cambio de clave una vez. Solicitudes: {api.ChangeCalls}. Mensaje de la pantalla: {viewModel.Message}");
        MobileFlowAssertions.AssertAccepted("cambio de clave", response, viewModel.Message);
        Assert.True(ReferenceEquals(updatedSession, storage.SavedSession), "Se esperaba sustituir la sesión guardada por la sesión actualizada que devolvió la API simulada.");
        Assert.False(storage.SavedSession!.MustChangePassword, "La sesión actualizada todavía exige cambiar la contraseña.");
        Assert.True(shell.RefreshNavigationCalls == 1, $"Se esperaba actualizar la navegación una vez. Actualizaciones: {shell.RefreshNavigationCalls}.");
    }

    private static async Task RunAsync(ChangePasswordViewModel viewModel)
    {
        var method = typeof(ChangePasswordViewModel).GetMethod("ChangePasswordAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await (Task)method.Invoke(viewModel, null)!;
    }

    private sealed class FakeAuthApiService : AuthApiService
    {
        public ApiEnvelope<AuthSession>? Response { get; set; }
        public int ChangeCalls { get; private set; }

        public override Task<ApiEnvelope<AuthSession>?> ChangePasswordAsync(
            string currentPassword,
            string newPassword,
            string confirmNewPassword)
        {
            ChangeCalls++;
            return Task.FromResult(Response);
        }
    }

    private sealed class FakeSessionStorageService : SessionStorageService
    {
        public AuthSession? SavedSession { get; private set; }
        public override Task SaveSessionAsync(AuthSession session)
        {
            SavedSession = session;
            return Task.CompletedTask;
        }
    }
}

internal static class MobileFlowAssertions
{
    public static void AssertAccepted(string operation, ApiEnvelope<AuthSession> response, string viewModelMessage)
    {
        Assert.True(response.Success,
            $"El caso de {operation} espera una respuesta exitosa, pero la API simulada devolvió Success = false. " +
            $"Mensaje configurado en la respuesta simulada: «{response.Message}».");
        Assert.True(response.Data is not null,
            $"La API simulada respondió con éxito en el caso de {operation}, pero devolvió Data = null. Se esperaba una sesión.");
        Assert.True(string.IsNullOrEmpty(viewModelMessage),
            $"La API simulada respondió con éxito en el caso de {operation}, pero el ViewModel mostró: «{viewModelMessage}».");
    }
}
