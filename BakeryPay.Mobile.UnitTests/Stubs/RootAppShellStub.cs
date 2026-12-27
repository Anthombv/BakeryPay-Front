namespace BakeryPay.Mobile;

// Usa el mismo nombre y namespace que el AppShell real. Cuenta cuántas veces
// el ViewModel pide actualizar la navegación tras guardar la sesión.
public class AppShell : Shell
{
    public int RefreshNavigationCalls { get; private set; }

    public Task RefreshNavigationAsync()
    {
        RefreshNavigationCalls++;
        return Task.CompletedTask;
    }
}
