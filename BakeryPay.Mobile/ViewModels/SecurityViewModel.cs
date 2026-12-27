using BakeryPay.Mobile.Services;
using BakeryPay.Mobile.Services.Biometric;

namespace BakeryPay.Mobile.ViewModels;

public class SecurityViewModel : BaseViewModel
{
    private readonly AuthApiService _authApiService;
    private readonly SessionStorageService _sessionStorageService;
    private readonly DeviceInstallationService _deviceInstallationService;
    private readonly IBiometricService _biometricService;
    private string _email = string.Empty;
    private string _fullName = string.Empty;
    private string _message = string.Empty;
    private string _biometricStatus = "Biometria no registrada";
    private bool _isBiometricRegistered;
    private bool _exportFacialRecord;
    private bool _canExportSyntheticFingerprint;
    private string _facialActionText = "Registrar reconocimiento facial";

    public SecurityViewModel(
        AuthApiService authApiService,
        SessionStorageService sessionStorageService,
        DeviceInstallationService deviceInstallationService,
        IBiometricService biometricService)
    {
        _authApiService = authApiService;
        _sessionStorageService = sessionStorageService;
        _deviceInstallationService = deviceInstallationService;
        _biometricService = biometricService;

        Title = "Seguridad";
        RegisterDeviceBiometricCommand = new AsyncCommand(RegisterDeviceBiometricAsync);
        ExportSyntheticFingerprintCommand = new AsyncCommand(ExportSyntheticFingerprintAsync);
        RegisterBiometricCommand = new AsyncCommand(RegisterBiometricAsync);
        OpenChangePasswordCommand = new AsyncCommand(OpenChangePasswordAsync);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string FullName
    {
        get => _fullName;
        set => SetProperty(ref _fullName, value);
    }

    public string Message
    {
        get => _message;
        set => SetProperty(ref _message, value);
    }

    public string BiometricStatus
    {
        get => _biometricStatus;
        set => SetProperty(ref _biometricStatus, value);
    }

    public bool IsBiometricRegistered
    {
        get => _isBiometricRegistered;
        set => SetProperty(ref _isBiometricRegistered, value);
    }

    public string FacialActionText
    {
        get => _facialActionText;
        set => SetProperty(ref _facialActionText, value);
    }

    public bool ExportFacialRecord
    {
        get => _exportFacialRecord;
        set => SetProperty(ref _exportFacialRecord, value);
    }

    public AsyncCommand RegisterDeviceBiometricCommand { get; }
    public AsyncCommand ExportSyntheticFingerprintCommand { get; }
    public bool CanExportSyntheticFingerprint
    {
        get => _canExportSyntheticFingerprint;
        private set => SetProperty(ref _canExportSyntheticFingerprint, value);
    }
    public AsyncCommand RegisterBiometricCommand { get; }
    public AsyncCommand OpenChangePasswordCommand { get; }

    public async Task LoadAsync()
    {
        var session = await _sessionStorageService.GetSessionAsync();
        if (session is null)
        {
            await Shell.Current.GoToAsync("//login");
            return;
        }

        Email = session.Email;
        CanExportSyntheticFingerprint = session.Role == "Administrator";
        FullName = session.FullName;
        IsBiometricRegistered = session.BiometricEnabled;
        BiometricStatus = session.BiometricEnabled
            ? "Biometria registrada para este dispositivo"
            : "Biometria no registrada";
        FacialActionText = session.BiometricEnabled
            ? "Actualizar reconocimiento facial"
            : "Registrar reconocimiento facial";
    }

    private async Task ExportSyntheticFingerprintAsync()
    {
        if (IsBusy)
            return;

        IsBusy = true;
        Message = string.Empty;
        try
        {
            var response = await _authApiService.GenerateSyntheticFingerprintAsync();
            if (response?.Success != true || response.Data is not { RecordBytes.Length: > 0 } export)
            {
                Message = response?.Message ?? "No se pudo generar el registro dactilar de demostración.";
                return;
            }

            Message = $"Registro sintético guardado en SQL Server. ID: {export.Id}";
            var directory = Path.Combine(FileSystem.CacheDirectory, "sharing-root");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, $"huella-sintetica-{export.Id:N}.fmr");
            await File.WriteAllBytesAsync(path, export.RecordBytes);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Registro dactilar sintético",
                File = new ShareFile(path, "application/octet-stream")
            });
        }
        catch (Exception)
        {
            Message = string.IsNullOrEmpty(Message)
                ? "No se pudo obtener el registro dactilar de demostración. Revisa la conexión con el servidor."
                : $"{Message}\nNo se pudo compartir el archivo.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RegisterBiometricAsync()
    {
        var registered = false;
        try
        {
            IsBusy = true;
            Message = string.Empty;

            var exportRecord = ExportFacialRecord;
            // Toma una sola foto para el enrolamiento y, si se pidió, para la exportación.
            var imageBytes = await FacialCameraCapture.CaptureAsync();
            if (imageBytes is null)
            {
                Message = "Se canceló la captura facial.";
                return;
            }

            // Base64 permite enviar los bytes del JPEG dentro del JSON de la solicitud.
            var response = await _authApiService.RegisterFacialAsync(Convert.ToBase64String(imageBytes), exportRecord);

            if (response?.Success != true || response.Data is null)
            {
                Message = response?.Message ?? "No fue posible registrar el reconocimiento facial.";
                return;
            }

            registered = true;
            ExportFacialRecord = false;
            // Separa el archivo de intercambio de la sesión que se guarda en el teléfono.
            var record = response.Data.FacialInterchangeRecord;
            response.Data.FacialInterchangeRecord = null;
            await _sessionStorageService.SaveSessionAsync(response.Data);
            IsBiometricRegistered = true;
            FacialActionText = "Actualizar reconocimiento facial";
            BiometricStatus = "Reconocimiento facial registrado correctamente";
            Message = "Reconocimiento facial habilitado para futuros ingresos.";
            if (exportRecord)
            {
                if (record is not { Length: > 0 })
                {
                    Message = "El rostro quedó registrado, pero el servidor no devolvió el archivo de intercambio.";
                    return;
                }

                var directory = Path.Combine(FileSystem.CacheDirectory, "sharing-root");
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, $"registro-facial-{Guid.NewGuid():N}.bdir");
                // Escribe el registro recibido en caché para que Android pueda compartirlo.
                await File.WriteAllBytesAsync(path, record);
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = "Registro facial ISO/IEC 19794-5",
                    File = new ShareFile(path, "application/octet-stream")
                });
            }
        }
        catch (Exception ex)
        {
            Message = registered
                ? $"El rostro quedó registrado, pero la app no pudo completar la operación: {ex.Message}"
                : ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RegisterDeviceBiometricAsync()
    {
        try
        {
            IsBusy = true;
            Message = string.Empty;

            var availability = await _biometricService.GetAvailabilityAsync();
            if (!availability.IsAvailable)
            {
                Message = "No hay una huella fuerte configurada. Registrala primero en los ajustes de Android.";
                return;
            }

            var authentication = await _biometricService.AuthenticateAsync(
                "Registrar huella en BakeryPay",
                "Confirma tu huella para vincular este dispositivo.");
            if (!authentication.Success)
            {
                Message = authentication.Message;
                return;
            }

            var deviceId = await _deviceInstallationService.GetOrCreateDeviceIdAsync();
            var deviceSecret = await _deviceInstallationService.GetOrCreateDeviceSecretAsync();
            BiometricEvaluationLog.Write("REGISTER_API_STARTED");
            var response = await _authApiService.RegisterBiometricAsync(
                deviceId,
                DeviceInfo.Current.Name,
                DeviceInfo.Current.Platform.ToString(),
                deviceSecret,
                (int)Models.BiometricTypeOption.Fingerprint);
            BiometricEvaluationLog.Write(
                "REGISTER_API_RESULT",
                ("success", response?.Success == true),
                ("hasSession", response?.Data is not null));
            if (response?.Success != true || response.Data is null)
            {
                Message = response?.Message ?? "No fue posible vincular la huella del dispositivo.";
                return;
            }

            await _sessionStorageService.SaveSessionAsync(response.Data);
            IsBiometricRegistered = true;
            BiometricStatus = "Huella del dispositivo registrada correctamente";
            Message = "El sensor confirmo la huella y el dispositivo quedo vinculado.";
        }
        catch (Exception ex)
        {
            Message = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private Task OpenChangePasswordAsync() => Shell.Current.GoToAsync("//change-password");
}
