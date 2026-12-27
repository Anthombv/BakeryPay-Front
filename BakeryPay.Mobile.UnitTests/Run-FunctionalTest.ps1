param(
    [ValidateRange(1, 3)]
    [int]$TestNumber
)

$tests = @(
    @{ Title = "Inicio de sesión"; Filter = "SuccessfulLoginFunctionalTests.Login_ShouldOpenApplication_WhenCredentialsAreCorrect" }
    @{ Title = "Registro de cajera"; Filter = "CashierRegistrationFunctionalTests.Registration_ShouldOpenApplication_WhenInformationIsComplete" }
    @{ Title = "Cambio de clave"; Filter = "PasswordChangeFunctionalTests.PasswordChange_ShouldSaveUpdatedSession" }
)
$project = Join-Path $PSScriptRoot "BakeryPay.Mobile.UnitTests.csproj"
$selected = if ($PSBoundParameters.ContainsKey("TestNumber")) { $TestNumber } else { 1..$tests.Count }
$passed = 0

foreach ($number in $selected) {
    $test = $tests[$number - 1]
    Write-Host ""
    Write-Host "PRUEBA FUNCIONAL $number/$($tests.Count) - $($test.Title)" -ForegroundColor Cyan

    dotnet test $project `
        --filter "FullyQualifiedName~$($test.Filter)" `
        --tl:off --verbosity quiet --logger "console;verbosity=minimal"

    if ($LASTEXITCODE -eq 0) {
        $passed++
        Write-Host "APROBADA - $($test.Title)" -ForegroundColor Green
    } else {
        Write-Host "FALLIDA - $($test.Title)" -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "$passed de $(@($selected).Count) pruebas aprobadas."
if ($passed -ne @($selected).Count) { exit 1 }
exit 0
