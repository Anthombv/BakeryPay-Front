# Prueba E2E de BakeryPay

La prueba abre BakeryPay en un telefono Android, inicia sesión, verifica el Dashboard, crea un proveedor y registra un pago.

## Requisitos

- Backend y SQL Server iniciados.
- BakeryPay instalada en el telefono con la URL correcta del backend.
- Telefono conectado por USB y visible con `adb devices`.
- Appium iniciado y driver `uiautomator2` instalado.
- El usuario utilizado debe ser cajera.
- Cierre sesion manualmente y deje BakeryPay abierta y visible en el login.
- No cierre, minimice ni cambie de aplicacion mientras se crea la sesion de Appium.
- Debe estar instalada la version actual de `BakeryPay.Mobile`, no solamente este proyecto de pruebas.

## Ejecucion

En una primera terminal:

```powershell
appium
```

En PowerShell, desde la raiz del sistema:

```powershell
$env:BAKERYPAY_E2E_EMAIL = "correo-de-la-cajera"
$env:BAKERYPAY_E2E_PASSWORD = "clave-de-la-cajera"
$env:BAKERYPAY_DEVICE_UDID = "identificador-mostrado-por-adb-devices"
dotnet test client/BakeryPay.Mobile.E2ETests
```

`BAKERYPAY_DEVICE_UDID` es opcional cuando solamente hay un dispositivo Android conectado.

La prueba se conecta a la pantalla que ya esta visible y no necesita conocer la actividad Android.
