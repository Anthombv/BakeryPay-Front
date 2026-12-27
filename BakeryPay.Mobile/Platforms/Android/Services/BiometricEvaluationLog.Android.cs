#if ANDROID
using Android.Util;

namespace BakeryPay.Mobile.Services.Biometric;

internal static class BiometricEvaluationLog
{
    public const string AndroidTag = "BakeryPayBiometric";

    public static void Write(string eventName, params (string Key, object? Value)[] values)
    {
#if DEBUG
        var details = string.Join(';', values.Select(value => $"{Sanitize(value.Key)}={Sanitize(value.Value)}"));
        var message = string.IsNullOrWhiteSpace(details)
            ? $"BAKERYPAY_BIOMETRIC|{Sanitize(eventName)}"
            : $"BAKERYPAY_BIOMETRIC|{Sanitize(eventName)}|{details}";
        Log.Info(AndroidTag, message);
#endif
    }

    private static string Sanitize(object? value) =>
        (value?.ToString() ?? string.Empty)
        .Replace('|', '_')
        .Replace(';', '_')
        .Replace('\r', ' ')
        .Replace('\n', ' ');
}
#endif
