$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path (Join-Path $root "aspnet-core"))) {
    $root = "d:\POSsystem"
}
$hostProject = Join-Path $root "aspnet-core\src\SmartPos.Web.Host\SmartPos.Web.Host.csproj"
$deployDir = Join-Path $root "publish\webhost"
$angularDist = Join-Path $root "angular\dist\verona-ng"
$backupDir = Join-Path $root ("publish\_backup_" + (Get-Date -Format "yyyyMMdd_HHmmss"))
Write-Host ("Root: " + $root)

New-Item -ItemType Directory -Path $backupDir -Force | Out-Null

if (Test-Path (Join-Path $deployDir "appsettings.json")) {
    Copy-Item (Join-Path $deployDir "appsettings.json") (Join-Path $backupDir "appsettings.json") -Force
    Write-Host "Backed up appsettings.json"
}

$imageFolders = @(
    "CompanyImages","ProductImages","UserImages","BranchImages",
    "CustomerImages","OnlineOrderHeroImages","CategoryImages","DeveloperImages"
)
foreach ($folder in $imageFolders) {
    $src = Join-Path $deployDir ("wwwroot\" + $folder)
    if (Test-Path $src) {
        Copy-Item $src (Join-Path $backupDir $folder) -Recurse -Force
        Write-Host ("Backed up wwwroot\" + $folder)
    }
}

Write-Host "==> Publishing ASP.NET Host..."
if (Test-Path $deployDir) {
    Remove-Item $deployDir -Recurse -Force
}
dotnet publish $hostProject -c Release -o $deployDir
if ($LASTEXITCODE -ne 0) {
    throw ("dotnet publish failed: " + $LASTEXITCODE)
}

$appsettingsPath = Join-Path $deployDir "appsettings.json"
$backupSettings = Join-Path $backupDir "appsettings.json"
if (Test-Path $backupSettings) {
    Copy-Item $backupSettings $appsettingsPath -Force
    Write-Host "Restored production appsettings.json"
}

# Prefer siteasp SQL for site105439; keep Auth/Email secrets from prior production backup when present.
$prodSettings = @{
  ConnectionStrings = @{
    Default = "Server=db78327.public.databaseasp.net; Database=db78327; User Id=db78327; Password=9Rn-e3+DF@i5; Encrypt=False; MultipleActiveResultSets=True;"
  }
  App = @{
    ServerRootAddress = "https://aljannatapp.com/"
    ClientRootAddress = "https://aljannatapp.com/"
    RunDbSeed = $false
    # Skip EF migrate-on-boot in production (run migrations explicitly when deploying schema).
    SkipDbMigration = $true
    CorsOrigins = "http://localhost:4200,http://localhost:4201,http://localhost:8080,http://localhost:8081,http://localhost:3000,https://aljannatapp.com,http://aljannatapp.com,https://www.aljannatapp.com,http://www.aljannatapp.com"
    BranchActivation = @{ ExpirationHours = 72 }
  }
  Authentication = @{
    JwtBearer = @{
      IsEnabled = "true"
      SecurityKey = "SmartPos_A9411127C2254434BDF2BAE9DEF9E25A"
      Issuer = "SmartPos"
      Audience = "SmartPos"
    }
    Google = @{
      IsEnabled = "true"
      ClientId = "364022858643-t59a2gq3hl1mligror79vbtavfaf5fsh.apps.googleusercontent.com"
      ClientSecret = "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"
    }
    EmailLogin = @{
      IsEnabled = "true"
      CodeLength = 6
      ExpirationMinutes = 5
      ResendCooldownSeconds = 60
    }
  }
  Email = @{
    SmtpHost = "mail2576.mailasp.net"
    SmtpPort = 587
    EnableSsl = $true
    UserName = "postmaster@aljannatapp.com"
    Password = "qT=6@y7Q9Ep#"
    FromAddress = "postmaster@aljannatapp.com"
    FromDisplayName = "Al Jannat"
  }
  Swagger = @{ ShowSummaries = $false }
  Ai = @{
    GeminiApiKey = ""
    GeminiModel = "gemini-3.5-flash-lite"
    GeminiThinkingLevel = "MINIMAL"
    OpenAiApiKey = ""
    OpenAiModel = "gpt-4o-mini"
  }
}
if (Test-Path $backupSettings) {
    $prev = Get-Content $backupSettings -Raw | ConvertFrom-Json
    if ($prev.ConnectionStrings -and $prev.ConnectionStrings.Default) {
        $prodSettings.ConnectionStrings.Default = [string]$prev.ConnectionStrings.Default
    }
    if ($prev.Authentication -and $prev.Authentication.JwtBearer -and $prev.Authentication.JwtBearer.SecurityKey) {
        $prodSettings.Authentication.JwtBearer.SecurityKey = [string]$prev.Authentication.JwtBearer.SecurityKey
    }
    if ($prev.Authentication -and $prev.Authentication.Google) {
        if ($prev.Authentication.Google.ClientId) { $prodSettings.Authentication.Google.ClientId = [string]$prev.Authentication.Google.ClientId }
        if ($prev.Authentication.Google.ClientSecret) { $prodSettings.Authentication.Google.ClientSecret = [string]$prev.Authentication.Google.ClientSecret }
        if ($prev.Authentication.Google.IsEnabled) { $prodSettings.Authentication.Google.IsEnabled = [string]$prev.Authentication.Google.IsEnabled }
    }
    if ($prev.Email) {
        foreach ($k in @("SmtpHost","UserName","Password","FromAddress","FromDisplayName")) {
            if ($prev.Email.$k) { $prodSettings.Email[$k] = [string]$prev.Email.$k }
        }
        if ($null -ne $prev.Email.SmtpPort) { $prodSettings.Email.SmtpPort = [int]$prev.Email.SmtpPort }
        if ($null -ne $prev.Email.EnableSsl) { $prodSettings.Email.EnableSsl = [bool]$prev.Email.EnableSsl }
    }
    if ($prev.Ai) {
        if ($prev.Ai.GeminiApiKey) { $prodSettings.Ai.GeminiApiKey = [string]$prev.Ai.GeminiApiKey }
        if ($prev.Ai.GeminiModel) { $prodSettings.Ai.GeminiModel = [string]$prev.Ai.GeminiModel }
        if ($prev.Ai.GeminiThinkingLevel) { $prodSettings.Ai.GeminiThinkingLevel = [string]$prev.Ai.GeminiThinkingLevel }
        if ($prev.Ai.OpenAiApiKey) { $prodSettings.Ai.OpenAiApiKey = [string]$prev.Ai.OpenAiApiKey }
        if ($prev.Ai.OpenAiModel) { $prodSettings.Ai.OpenAiModel = [string]$prev.Ai.OpenAiModel }
    }
}
$prodSettings | ConvertTo-Json -Depth 20 | Set-Content $appsettingsPath -Encoding UTF8
Write-Host "Wrote production appsettings.json for aljannatapp.com (databaseasp)"

$webConfigPath = Join-Path $deployDir "web.config"
if (Test-Path $webConfigPath) {
    $wc = Get-Content $webConfigPath -Raw
    $wc = $wc -replace 'hostingModel="InProcess"', 'hostingModel="OutOfProcess"'
    # Keep stdout off in production (disk I/O + file locks on shared hosting).
    $wc = $wc -replace 'stdoutLogEnabled="true"', 'stdoutLogEnabled="false"'
    if ($wc -notmatch 'applicationInitialization') {
        $initBlock = "      <applicationInitialization doAppInitAfterRestart=`"true`">`r`n        <add initializationPage=`"/health`" />`r`n      </applicationInitialization>`r`n    </system.webServer>"
        $wc = $wc -replace '</system\.webServer>', $initBlock
    }
    Set-Content $webConfigPath -Value $wc -Encoding UTF8
    Write-Host "web.config: OutOfProcess + app init /health + stdout off"
}
New-Item -ItemType Directory -Path (Join-Path $deployDir "logs") -Force | Out-Null
Set-Content -Path (Join-Path $deployDir "logs\.keep") -Value ""

$wwwroot = Join-Path $deployDir "wwwroot"
if (-not (Test-Path $wwwroot)) {
    New-Item -ItemType Directory -Path $wwwroot | Out-Null
}

foreach ($folder in $imageFolders) {
    $src = Join-Path $backupDir $folder
    if (Test-Path $src) {
        $dest = Join-Path $wwwroot $folder
        if (-not (Test-Path $dest)) {
            New-Item -ItemType Directory -Path $dest | Out-Null
        }
        Copy-Item (Join-Path $src "*") $dest -Recurse -Force
    }
}

# Also merge images saved while running `dotnet run` from the Host project
# (uploads land in Host/wwwroot, not publish\webhost).
$hostWwwroot = Join-Path $root "aspnet-core\src\SmartPos.Web.Host\wwwroot"
foreach ($folder in $imageFolders) {
    $src = Join-Path $hostWwwroot $folder
    if (-not (Test-Path $src)) {
        continue
    }
    $dest = Join-Path $wwwroot $folder
    if (-not (Test-Path $dest)) {
        New-Item -ItemType Directory -Path $dest | Out-Null
    }
    Copy-Item (Join-Path $src "*") $dest -Recurse -Force
    Write-Host ("Merged Host wwwroot\" + $folder)
}

Write-Host "==> Copying Angular SPA..."
Copy-Item -Path (Join-Path $angularDist "*") -Destination $wwwroot -Recurse -Force
if (-not (Test-Path (Join-Path $wwwroot "index.html"))) {
    throw "index.html missing after Angular copy"
}

Write-Host ("DONE package: " + $deployDir)
Write-Host ("index.html: " + (Get-Item (Join-Path $wwwroot "index.html")).LastWriteTime)
Write-Host ("Host dll: " + (Get-Item (Join-Path $deployDir "SmartPos.Web.Host.dll")).LastWriteTime)
