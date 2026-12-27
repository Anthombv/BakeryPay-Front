#if ANDROID
using AndroidX.Biometric;
using AndroidX.Core.Content;
using AndroidX.Fragment.App;
using AndroidX.Core.Hardware.Fingerprint;
using BakeryPay.Mobile.Models;
using Microsoft.Maui.ApplicationModel;

namespace BakeryPay.Mobile.Services.Biometric;

public partial class NativeBiometricService
{
    public partial Task<BiometricAvailability> GetAvailabilityAsync()
    {
        var activity = Platform.CurrentActivity as FragmentActivity;
        if (activity is null)
        {
            return Task.FromResult(new BiometricAvailability());
        }

        var result = BiometricManager.From(activity).CanAuthenticate(BiometricManager.Authenticators.BiometricStrong);
        var fingerprintManager = FingerprintManagerCompat.From(activity);
        var fingerprintHardwareDetected = fingerprintManager?.IsHardwareDetected == true;
        var fingerprintEnrolled = fingerprintManager?.HasEnrolledFingerprints == true;
        var hasFingerprint = fingerprintHardwareDetected && fingerprintEnrolled;
        BiometricEvaluationLog.Write(
            "AVAILABILITY",
            ("available", result == BiometricManager.BiometricSuccess && hasFingerprint),
            ("strongStatus", result),
            ("fingerprintHardware", fingerprintHardwareDetected),
            ("fingerprintEnrolled", fingerprintEnrolled));
        return Task.FromResult(new BiometricAvailability
        {
            IsAvailable = result == BiometricManager.BiometricSuccess && hasFingerprint,
            BiometricType = result == BiometricManager.BiometricSuccess && hasFingerprint
                ? BiometricTypeOption.Fingerprint
                : BiometricTypeOption.None,
            DisplayName = hasFingerprint ? "Huella dactilar" : "Huella no disponible"
        });
    }

    public partial Task<bool> IsAvailableAsync()
    {
        return GetAvailabilityAsync().ContinueWith(task => task.Result.IsAvailable);
    }

    public partial Task<BiometricResult> AuthenticateAsync(string title, string subtitle)
    {
        var activity = Platform.CurrentActivity as FragmentActivity;
        if (activity is null)
        {
            return Task.FromResult(new BiometricResult
            {
                Success = false,
                Message = "No hay una actividad Android disponible para biometria."
            });
        }

        var tcs = new TaskCompletionSource<BiometricResult>();

        MainThread.BeginInvokeOnMainThread(() =>
        {
            var executor = ContextCompat.GetMainExecutor(activity);
            if (executor is null)
            {
                tcs.TrySetResult(new BiometricResult
                {
                    Success = false,
                    Message = "No fue posible inicializar la biometria en Android."
                });
                return;
            }

            var callback = new PromptCallback(tcs);
            var prompt = new BiometricPrompt(activity, executor, callback);
            var promptInfo = new BiometricPrompt.PromptInfo.Builder()
                .SetTitle(title)
                .SetSubtitle(subtitle)
                .SetAllowedAuthenticators(BiometricManager.Authenticators.BiometricStrong)
                .SetNegativeButtonText("Cancelar")
                .Build();

            BiometricEvaluationLog.Write("PROMPT_SHOWN", ("authenticator", "BIOMETRIC_STRONG"));
            prompt.Authenticate(promptInfo);
        });

        return tcs.Task;
    }

    private sealed class PromptCallback : BiometricPrompt.AuthenticationCallback
    {
        private readonly TaskCompletionSource<BiometricResult> _tcs;

        public PromptCallback(TaskCompletionSource<BiometricResult> tcs)
        {
            _tcs = tcs;
        }

        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult result)
        {
            base.OnAuthenticationSucceeded(result);
            BiometricEvaluationLog.Write("AUTH_SUCCESS");
            _tcs.TrySetResult(new BiometricResult
            {
                Success = true,
                Message = "Autenticacion biometrica exitosa."
            });
        }

        public override void OnAuthenticationError(int errorCode, Java.Lang.ICharSequence? errString)
        {
            var safeError = errString ?? new Java.Lang.String("La autenticacion biometrica fue cancelada.");
            base.OnAuthenticationError(errorCode, safeError);

            BiometricEvaluationLog.Write("AUTH_ERROR", ("code", errorCode), ("message", safeError));

            _tcs.TrySetResult(new BiometricResult
            {
                Success = false,
                Message = safeError.ToString() ?? "La autenticacion biometrica fue cancelada."
            });
        }

        public override void OnAuthenticationFailed()
        {
            base.OnAuthenticationFailed();
            BiometricEvaluationLog.Write("AUTH_FAILED");
        }
    }
}
#endif
