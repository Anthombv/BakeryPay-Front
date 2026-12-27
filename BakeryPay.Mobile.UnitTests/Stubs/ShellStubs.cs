namespace Microsoft.Maui.Controls;

// Sustituye el Shell de MAUI para ejecutar los ViewModels sin abrir la app.
// Cada prueba asigna su propio Shell.Current. GoToAsync completa sin abrir pantallas.
public class Shell
{
    public static Shell Current { get; set; } = new();
    public Task GoToAsync(string route) => Task.CompletedTask;
}
