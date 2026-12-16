param(
    [switch]$BrezEnotskih,
    [switch]$Pusti
)

$ErrorActionPreference = 'Stop'
$koren = Split-Path -Parent $PSScriptRoot
Set-Location $koren

function Write-Korak($besedilo) { Write-Host "`n=== $besedilo ===" -ForegroundColor Cyan }

$uspeh = $true

try {
    if (-not $BrezEnotskih) {
        Write-Korak 'Enotski testi (MSTest)'
        dotnet test Krvko_API.test/Krvko_API.test.csproj --configuration Release
        if ($LASTEXITCODE -ne 0) { throw 'Enotski testi so padli – Docker koraka ne izvedem (tako kot cevovod).' }
    }

    Write-Korak 'Gradnja slike in zagon MySQL + API'
    docker compose down -v --remove-orphans | Out-Null
    docker compose up -d --build
    if ($LASTEXITCODE -ne 0) { throw 'docker compose up ni uspel.' }

    Write-Korak 'Čakam na API (http://localhost:8080/)'
    $pripravljen = $false
    for ($i = 1; $i -le 40; $i++) {
        try {
            $odgovor = Invoke-WebRequest -Uri 'http://localhost:8080/' -UseBasicParsing -TimeoutSec 3
            if ($odgovor.StatusCode -eq 200) { $pripravljen = $true; break }
        } catch { }
        Write-Host "  čakam ($i/40)..."
        Start-Sleep -Seconds 3
    }
    if (-not $pripravljen) {
        docker compose logs api
        throw 'API se ni zagnal.'
    }
    Write-Host '  API je pripravljen.' -ForegroundColor Green

    Write-Korak 'Funkcionalni testi (Newman)'
    New-Item -ItemType Directory -Force -Path (Join-Path $koren 'TestResults\newman') | Out-Null
    docker compose run --rm newman
    if ($LASTEXITCODE -ne 0) {
        Write-Korak 'Dnevnik API-ja (ob napaki)'
        docker compose logs --tail 100 api
        throw 'Postman testi so padli.'
    }
}
catch {
    $uspeh = $false
    Write-Host "`nNAPAKA: $($_.Exception.Message)" -ForegroundColor Red
}
finally {
    if ($Pusti) {
        Write-Host "`nOkolje teče: API http://localhost:8080, baza localhost:3308 (root / ci_geslo123)." -ForegroundColor Yellow
        Write-Host 'Ustavi z:  docker compose down -v' -ForegroundColor Yellow
    } else {
        Write-Korak 'Pospravljanje'
        docker compose down -v --remove-orphans | Out-Null
    }
}

if ($uspeh) {
    Write-Host "`nVSE ZELENO – lahko pushaš." -ForegroundColor Green
    exit 0
} else {
    Write-Host "`nNekaj je padlo – popravi pred pushem." -ForegroundColor Red
    exit 1
}
