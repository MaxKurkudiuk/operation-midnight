<#
.SYNOPSIS
  Запускає «Операцію: Північ» локально + MS Dev Tunnels: друзі грають через
  посилання у звичайному браузері — без встановлень і акаунтів на їхніх пристроях.

.DESCRIPTION
  Крок 1. За потреби збирає фронтенд (npx ng build) — бекенд роздає білд сам
          (Frontend:DistPath в appsettings.json), тож уся гра на одному порті.
  Крок 2. Піднімає бекенд (Development-оточення з launchSettings) на
          http://localhost:<Port>.
  Крок 3. Створює (якщо ще немає) та хостить постійний тунель MS Dev Tunnels
          з anonymous-доступом на порт <Port>. URL тунеля стабільний:
          другий гравець може зберегти його в закладки.

  Ctrl+C зупиняє тунель і бекенд.

.PARAMETER TunnelId
  Ім'я тунелю (визначає постійний URL). За замовчуванням: operation-midnight.

.PARAMETER Port
  Порт бекенду/тунелю. За замовчуванням: 5000 (як launchSettings).

.PARAMETER RebuildFrontend
  Примусово перебудувати фронтенд, навіть якщо білд уже існує.

.EXAMPLE
  pwsh -File scripts/run-tunnel.ps1

.EXAMPLE
  pwsh -File scripts/run-tunnel.ps1 -RebuildFrontend -TunnelId midnight-2
#>
[CmdletBinding()]
param(
    [string]$TunnelId = "operation-midnight",
    [int]$Port = 5000,
    [switch]$RebuildFrontend
)

$ErrorActionPreference = "Stop"

# UTF-8 для консолі та перенаправлень, інакше український текст стає «?» у логах.
try {
    $OutputEncoding = [Console]::InputEncoding = [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new()
} catch { }

$repoRoot       = Split-Path $PSScriptRoot -Parent
$backendProject = Join-Path $repoRoot "backend/OperationMidnight.Api"
$frontendDir    = Join-Path $repoRoot "frontend/escape-room-ui"
$distIndex      = Join-Path $frontendDir "dist/escape-room-ui/browser/index.html"
$backendLog     = Join-Path ([System.IO.Path]::GetTempPath()) "operation-midnight-backend.log"
$backendLogErr  = Join-Path ([System.IO.Path]::GetTempPath()) "operation-midnight-backend.err.log"

# --- 0. devtunnel CLI -------------------------------------------------------
$script:DevTunnel = $null
$cmd = Get-Command devtunnel -ErrorAction SilentlyContinue
if ($cmd) {
    $script:DevTunnel = $cmd.Source
} else {
    $wingetPkg = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Directory `
        -Filter "Microsoft.devtunnel_*" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($wingetPkg) {
        $exe = Join-Path $wingetPkg.FullName "devtunnel.exe"
        if (Test-Path $exe) { $script:DevTunnel = $exe }
    }
}
if (-not $script:DevTunnel) {
    Write-Host "devtunnel CLI не знайдено. Встанови: winget install Microsoft.devtunnel" -ForegroundColor Yellow
    exit 1
}

# Обгортка над devtunnel: кодує помилки сам, тому мусимо читати exit code.
function Invoke-Dt {
    param([string[]]$DtArgs, [switch]$IgnoreError)
    $prev = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $out = & $script:DevTunnel @DtArgs 2>&1 | Out-String
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $prev
    }
    if ($code -ne 0 -and -not $IgnoreError) {
        throw "Команда 'devtunnel $($DtArgs -join ' ')' завершилася з кодом $code :`n$out"
    }
    return [pscustomobject]@{ ExitCode = $code; Output = $out.Trim() }
}

# --- 0a. Логін (перший раз — інтерактивний, відкриється браузер) --------------
$userInfo = Invoke-Dt @("user", "show") -IgnoreError
if ($userInfo.Output -match "Not logged in") {
    Write-Host "Не виконано вхід до devtunnel. Зараз відкриється браузер — увійди в MS/GitHub-акаунт." -ForegroundColor Yellow
    & $script:DevTunnel user login
    if ($LASTEXITCODE -ne 0) { throw "Вхід не виконано." }
}

# --- 0b. Порт вільний? -------------------------------------------------------
$listener = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue |
    Select-Object -First 1
if ($listener) {
    $proc = Get-Process -Id $listener.OwningProcess -ErrorAction SilentlyContinue
    $procName = if ($proc) { " ($($proc.ProcessName))" } else { "" }
    Write-Host "Порт $Port уже зайнятий — процес PID $($listener.OwningProcess)$procName." -ForegroundColor Red
    Write-Host "Скоріш за все, це стара інстанція бекенду. Зупини її та перезапусти скрипт" -ForegroundColor Red
    Write-Host "(або запусти з -Port <інший порт>)." -ForegroundColor Red
    exit 1
}

# --- 1. Фронтенд -------------------------------------------------------------
if ($RebuildFrontend -or -not (Test-Path $distIndex)) {
    Write-Host "Збираю фронтенд (npx ng build)..." -ForegroundColor Cyan
    Push-Location $frontendDir
    try {
        npx ng build
        if ($LASTEXITCODE -ne 0) { throw "npx ng build завершився з кодом $LASTEXITCODE." }
    } finally {
        Pop-Location
    }
} else {
    Write-Host "Білд фронтенду уже існує (для перезбірки: -RebuildFrontend)." -ForegroundColor DarkGray
}

# --- 2. Бекенд (фоново) ------------------------------------------------------
Write-Host "Запускаю бекенд на http://localhost:$Port ..." -ForegroundColor Cyan
$backend = Start-Process -FilePath "dotnet" `
    -ArgumentList @("run", "--", "--urls", "http://localhost:$Port") `
    -WorkingDirectory $backendProject `
    -WindowStyle Hidden -PassThru `
    -RedirectStandardOutput $backendLog -RedirectStandardError $backendLogErr

try {
    $deadline = (Get-Date).AddSeconds(90)
    while ($true) {
        if ((Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue)) { break }
        if ($backend.HasExited) { throw "Бекенд достроково завершився (код $($backend.ExitCode)). Див. лог: $backendLogErr" }
        if ((Get-Date) -gt $deadline) { throw "Бекенд не піднявся за 90 с. Див. лог: $backendLogErr" }
        Start-Sleep -Milliseconds 500
    }
    Write-Host "Бекенд слухає http://localhost:$Port (лог: $backendLog)." -ForegroundColor Green

    # --- 3. Тунель: створити за потреби + гарантувати порт ---------------------
    $showResult = Invoke-Dt @("show", $TunnelId) -IgnoreError
    if ($showResult.ExitCode -ne 0 -or $showResult.Output -match "not found") {
        Write-Host "Створюю тунель '$TunnelId' (anonymous-доступ)..." -ForegroundColor Cyan
        Invoke-Dt @("create", $TunnelId, "--allow-anonymous", "-d", "Operation: Midnight") | Out-Null
    }
    $portResult = Invoke-Dt @("port", "create", $TunnelId, "-p", "$Port", "--protocol", "http") -IgnoreError
    if ($portResult.ExitCode -ne 0) {
        # «порт уже існує» — нормальна ситуація при повторному запуску скрипта.
        Write-Host "Порт ${Port} у тунелі: $($portResult.Output)" -ForegroundColor DarkGray
    }

    Write-Host ""
    Write-Host "=== Тунель '$TunnelId' ===" -ForegroundColor Magenta
    (Invoke-Dt @("show", $TunnelId)).Output | Write-Host
    Write-Host ""
    Write-Host "Хостую тунель (Ctrl+C — зупинити все)..." -ForegroundColor Magenta
    & $script:DevTunnel host $TunnelId
}
finally {
    Write-Host ""
    Write-Host "Зупиняю бекенд..." -ForegroundColor Yellow
    $listener = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue |
        Select-Object -First 1
    if ($listener) { Stop-Process -Id $listener.OwningProcess -Force -ErrorAction SilentlyContinue }
    if ($backend -and -not $backend.HasExited) {
        Stop-Process -Id $backend.Id -Force -ErrorAction SilentlyContinue
    }
}
