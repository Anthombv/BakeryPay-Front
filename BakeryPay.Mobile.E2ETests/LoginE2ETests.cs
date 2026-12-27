using NUnit.Framework;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.Enums;

namespace BakeryPay.Mobile.E2ETests;

[TestFixture]
public sealed class LoginE2ETests
{
    private const string AppPackage = "com.bakerypay.mobile";
    private AndroidDriver? _driver;

    [SetUp]
    public void SetUp()
    {
        var options = new AppiumOptions
        {
            PlatformName = "Android",
            AutomationName = AutomationName.AndroidUIAutomator2,
            DeviceName = "Android Phone"
        };

        options.AddAdditionalAppiumOption("appPackage", AppPackage);
        options.AddAdditionalAppiumOption("appActivity", "crc64b2c9196d0574412c.MainActivity");
        options.AddAdditionalAppiumOption("noReset", true);
        options.AddAdditionalAppiumOption("forceAppLaunch", true);
        options.AddAdditionalAppiumOption("newCommandTimeout", 180);
        options.AddAdditionalAppiumOption("adbExecTimeout", 120000);
        options.AddAdditionalAppiumOption("appWaitDuration", 120000);
        options.AddAdditionalAppiumOption("appWaitForLaunch", false);
        options.AddAdditionalAppiumOption("uiautomator2ServerLaunchTimeout", 120000);

        var deviceId = Environment.GetEnvironmentVariable("BAKERYPAY_DEVICE_UDID");
        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            options.AddAdditionalAppiumOption("udid", deviceId);
        }

        _driver = new AndroidDriver(
            new Uri("http://127.0.0.1:4723/"),
            options,
            TimeSpan.FromSeconds(180));
    }

    [TearDown]
    public void TearDown()
    {
        if (_driver is not null && TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
        {
            SaveScreenshotEvidence("CashierWorkflowFailure.png", "Pantalla donde fallo el flujo E2E");
        }

        _driver?.Quit();
    }

    [Test]
    public void Cashier_Login_CreateProvider_CreatePayment()
    {
        var email = GetRequiredEnvironmentVariable("BAKERYPAY_E2E_EMAIL");
        var password = GetRequiredEnvironmentVariable("BAKERYPAY_E2E_PASSWORD");
        var suffix = DateTime.UtcNow.ToString("MMddHHmmss");
        var providerName = $"Proveedor E2E {suffix}";
        var reference = $"E2E-{suffix}";

        TestContext.Progress.WriteLine("PASO 1: Iniciar sesion como cajera.");
        EnsureLoginScreen();
        TypeText("LoginEmailEntry", email);
        TypeText("LoginPasswordEntry", password);
        Click("LoginButton");
        Assert.That(FindVisible("DashboardTitle", TimeSpan.FromSeconds(45)).Text, Does.Contain("Dashboard"));

        TestContext.Progress.WriteLine("PASO 2: Abrir proveedores y registrar uno nuevo.");
        Click("OpenProvidersButton", allowScroll: true);
        FindAutomationIdOrText("ProvidersTitle", "Proveedores", TimeSpan.FromSeconds(30));
        Click("OpenProviderFormButton");

        TypeText("ProviderCodeEntry", $"PRV-{suffix}", allowScroll: true);
        TypeText("ProviderBusinessNameEntry", providerName, allowScroll: true);
        TypeText("ProviderTaxIdEntry", $"09{suffix}001", allowScroll: true);
        TypeText("ProviderFirstNameEntry", "Proveedor", allowScroll: true);
        TypeText("ProviderLastNameEntry", "Prueba", allowScroll: true);
        TypeText("ProviderIdentificationEntry", suffix, allowScroll: true);
        TypeText("ProviderEmailEntry", $"proveedor.e2e.{suffix}@bakerypay.test", allowScroll: true);
        TypeText("ProviderPhoneEntry", $"09{suffix[^8..]}", allowScroll: true);
        Click("CreateProviderButton", allowScroll: true);

        Assert.That(FindByText(providerName, TimeSpan.FromSeconds(45)).Displayed, Is.True);

        TestContext.Progress.WriteLine("PASO 3: Abrir pagos y registrar el pago para el proveedor creado.");
        _driver!.Navigate().Back();
        FindVisible("DashboardTitle", TimeSpan.FromSeconds(30));
        ClickWithTextFallback("PaymentsTab", "Pagos");
        FindAutomationIdOrText("PaymentsTitle", "Pagos", TimeSpan.FromSeconds(30));
        Click("OpenPaymentFormButton");

        TestContext.Progress.WriteLine($"Seleccionando '{providerName}' en la lista de proveedores del pago.");
        SelectPaymentProvider(providerName);
        TypeText("PaymentAmountEntry", "125.50", allowScroll: true);
        TypeText("PaymentCurrencyEntry", "USD", allowScroll: true);
        TypeText("PaymentReferenceEntry", reference, allowScroll: true);
        var enteredReference = FindVisible("PaymentReferenceEntry", TimeSpan.FromSeconds(10)).Text;
        Assert.That(enteredReference, Is.EqualTo(reference),
            "La referencia ingresada en el formulario de pago no coincide con la referencia E2E.");
        Click("CreatePaymentButton", allowScroll: true);

        Assert.That(FindByText(reference, TimeSpan.FromSeconds(45)).Displayed, Is.True);

        var evidenceDirectory = GetEvidenceDirectory();
        SaveScreenshotEvidence(
            $"CashierWorkflowSuccess-{suffix}.png",
            "Pago creado correctamente al finalizar el flujo E2E");

        var dataPath = Path.Combine(evidenceDirectory, $"CashierWorkflowData-{suffix}.txt");
        File.WriteAllLines(dataPath,
        [
            $"Proveedor={providerName}",
            $"ReferenciaPago={reference}",
            $"FechaUtc={DateTime.UtcNow:O}"
        ]);
        TestContext.AddTestAttachment(dataPath, "Datos generados por el flujo E2E");
        TestContext.Progress.WriteLine($"EVIDENCIA E2E: {evidenceDirectory}");
    }

    private static string GetEvidenceDirectory()
    {
        var evidenceDirectory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "E2EEvidence");
        Directory.CreateDirectory(evidenceDirectory);
        return evidenceDirectory;
    }

    private void SaveScreenshotEvidence(string fileName, string description)
    {
        try
        {
            var path = Path.Combine(GetEvidenceDirectory(), fileName);
            _driver!.GetScreenshot().SaveAsFile(path);
            TestContext.AddTestAttachment(path, description);
        }
        catch (WebDriverException)
        {
            // The Appium session may already be unavailable during cleanup.
        }
    }

    private void SelectPaymentProvider(string providerName)
    {
        Click("PaymentProviderPicker", allowScroll: true);
        var option = TryFindVisible(By.XPath($"//*[@text={ToXPathLiteral(providerName)}]"));
        if (option is null)
        {
            // Android muestra el Picker en un ListView separado del ScrollView del formulario.
            var providerText = System.Text.Json.JsonSerializer.Serialize(providerName);
            var scrollToOption = MobileBy.AndroidUIAutomator(
                "new UiScrollable(new UiSelector().className(\"android.widget.ListView\").scrollable(true))" +
                $".setMaxSearchSwipes(30).scrollIntoView(new UiSelector().text({providerText}))");
            option = TryFindVisible(scrollToOption);
        }

        if (option is null)
        {
            throw new WebDriverTimeoutException(
                $"El selector de proveedores del pago no mostró '{providerName}'. No se ingresó la referencia ni se envió el pago.");
        }

        option.Click();
    }

    private void TypeText(string automationId, string value, bool allowScroll = false)
    {
        AssertBakeryPayIsForeground();
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var element = FindVisible(automationId, TimeSpan.FromSeconds(20), allowScroll);
                element.Click();
                element.Clear();
                element.SendKeys(value);
                HideKeyboard();
                return;
            }
            catch (StaleElementReferenceException) when (attempt < 2)
            {
                Thread.Sleep(500);
            }
        }
    }

    private void EnsureLoginScreen()
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            if (TryFindByAutomationId("LoginEmailEntry") is not null)
            {
                return;
            }

            AssertBakeryPayIsForeground();

            var logout = TryFindByAutomationId("LogoutButton")
                ?? TryFindVisible(By.XPath("//*[@text='Salir' or @content-desc='Salir']"));
            if (logout is not null)
            {
                logout.Click();
                var confirm = FindVisibleBySelectors(
                    TimeSpan.FromSeconds(10),
                    MobileBy.AccessibilityId("Si"),
                    By.XPath("//*[@text='Si' or @text='Sí']"));
                confirm.Click();
                FindVisible("LoginEmailEntry", TimeSpan.FromSeconds(20));
                return;
            }

            Thread.Sleep(500);
        }

        throw new WebDriverTimeoutException("BakeryPay no mostro el login ni una sesion que pudiera cerrarse.");
    }

    private void Click(string automationId, bool allowScroll = false)
    {
        AssertBakeryPayIsForeground();
        FindVisible(automationId, TimeSpan.FromSeconds(30), allowScroll).Click();
    }

    private void ClickWithTextFallback(string automationId, string text)
    {
        AssertBakeryPayIsForeground();
        var element = TryFindByAutomationId(automationId);
        (element ?? FindByText(text, TimeSpan.FromSeconds(30))).Click();
    }

    private IWebElement FindAutomationIdOrText(string automationId, string text, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        var textSelector = By.XPath($"//*[@text={ToXPathLiteral(text)}]");
        while (DateTime.UtcNow < deadline)
        {
            var element = TryFindByAutomationId(automationId)
                ?? TryFindVisible(textSelector);
            if (element is not null)
            {
                return element;
            }

            Thread.Sleep(400);
        }

        throw new WebDriverTimeoutException($"No se encontro la pantalla {text} dentro de BakeryPay.");
    }

    private IWebElement FindVisible(string automationId, TimeSpan timeout, bool allowScroll = false)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            AssertBakeryPayIsForeground();
            var element = TryFindByAutomationId(automationId);
            if (element is not null)
            {
                return element;
            }

            if (allowScroll)
            {
                ScrollDown();
            }

            Thread.Sleep(500);
        }

        throw new WebDriverTimeoutException($"No se encontro el control {automationId} dentro de BakeryPay.");
    }

    private IWebElement FindVisibleBySelectors(TimeSpan timeout, params By[] selectors)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            foreach (var selector in selectors)
            {
                var element = TryFindVisible(selector);
                if (element is not null)
                {
                    return element;
                }
            }

            Thread.Sleep(300);
        }

        throw new WebDriverTimeoutException("No se encontro el control esperado dentro de BakeryPay.");
    }

    private IWebElement? TryFindVisible(By selector)
    {
        try
        {
            return _driver!.FindElements(selector).FirstOrDefault(x => x.Displayed);
        }
        catch (StaleElementReferenceException)
        {
            return null;
        }
    }

    private IWebElement? TryFindByAutomationId(string automationId) =>
        TryFindVisible(By.Id($"{AppPackage}:id/{automationId}"))
        ?? TryFindVisible(MobileBy.AccessibilityId(automationId));

    private IWebElement FindByText(string value, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        var selector = By.XPath($"//*[@text={ToXPathLiteral(value)}]");
        while (DateTime.UtcNow < deadline)
        {
            AssertBakeryPayIsForeground();
            var element = _driver!.FindElements(selector).FirstOrDefault(x => x.Displayed);
            if (element is not null)
            {
                return element;
            }

            ScrollDown();
            Thread.Sleep(500);
        }

        throw new WebDriverTimeoutException($"No se encontro el texto '{value}' dentro de BakeryPay.");
    }

    private void ScrollDown()
    {
        var windowSize = _driver!.Manage().Window.Size;
        var scrollContainer = _driver
            .FindElements(By.ClassName("android.widget.ScrollView"))
            .Where(x => x.Displayed && x.Size.Width > 0 && x.Size.Height > 0)
            .OrderBy(x => x.Size.Width)
            .FirstOrDefault();

        // Drag explicitly inside the narrowest ScrollView. Android otherwise
        // resolves scrollGesture against the full-page ScrollView behind the modal.
        var left = scrollContainer?.Location.X ?? 0;
        var top = scrollContainer?.Location.Y ?? 200;
        var width = scrollContainer?.Size.Width ?? windowSize.Width;
        var height = scrollContainer?.Size.Height ?? Math.Max(400, windowSize.Height - 350);
        var centerX = left + (width / 2);
        var startY = top + (int)(height * 0.78);
        var endY = top + (int)(height * 0.22);

        _driver.ExecuteScript("mobile: dragGesture", new Dictionary<string, object>
        {
            ["startX"] = centerX,
            ["startY"] = startY,
            ["endX"] = centerX,
            ["endY"] = endY,
            ["speed"] = 900
        });
    }

    private void HideKeyboard()
    {
        try
        {
            _driver!.HideKeyboard();
        }
        catch (WebDriverException)
        {
            // The keyboard was already closed.
        }
    }

    private void AssertBakeryPayIsForeground()
    {
        var currentPackage = _driver!.CurrentPackage;
        // Some Samsung devices report an empty package while MAUI is creating
        // or changing its native view hierarchy. The visible controls remain
        // the reliable signal during that short transition.
        if (string.IsNullOrWhiteSpace(currentPackage))
        {
            return;
        }

        if (!string.Equals(currentPackage, AppPackage, StringComparison.OrdinalIgnoreCase))
        {
            throw new WebDriverException($"BakeryPay perdio el primer plano. Paquete activo: {currentPackage}.");
        }
    }

    private static string ToXPathLiteral(string value) =>
        value.Contains('\'')
            ? $"concat('{value.Replace("'", "',\"'\",'")}')"
            : $"'{value}'";

    private static string GetRequiredEnvironmentVariable(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        Assert.That(value, Is.Not.Null.And.Not.Empty,
            $"Configura la variable de entorno {name} antes de ejecutar la prueba.");
        return value!;
    }
}
