$ErrorActionPreference = "Stop"

function Require-Env([string]$name) {
    $value = [Environment]::GetEnvironmentVariable($name)
    if ([string]::IsNullOrWhiteSpace($value)) {
        throw "Missing required environment variable: $name"
    }
    return $value
}

$websiteName = Require-Env "WEBSITE_NAME"
$serverComputerName = Require-Env "SERVER_COMPUTER_NAME"
$serverUsername = Require-Env "SERVER_USERNAME"
$serverPassword = Require-Env "SERVER_PASSWORD"
$source = Require-Env "DEPLOY_SOURCE"

if (-not (Test-Path (Join-Path $source "SmartPos.Web.Host.dll"))) {
    throw "Deploy package is missing SmartPos.Web.Host.dll"
}
if (-not (Test-Path (Join-Path $source "wwwroot\index.html"))) {
    throw "Deploy package is missing Angular wwwroot\index.html"
}

$msdeployCandidates = @(
    "C:\Program Files\IIS\Microsoft Web Deploy V3\msdeploy.exe",
    "C:\Program Files (x86)\IIS\Microsoft Web Deploy V3\msdeploy.exe",
    "C:\Program Files\IIS\Microsoft Web Deploy V4\msdeploy.exe"
)
$msdeploy = $msdeployCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $msdeploy) {
    throw "msdeploy.exe not found on this runner"
}

# Protected production files and upload folders stay on the live site.
$skipFiles = @(
    "appsettings.json",
    "appsettings.Production.json",
    "appsettings.Development.json",
    "web.config"
)
$skipDirs = @(
    "logs",
    "App_Data",
    "wwwroot[/\\]CompanyImages",
    "wwwroot[/\\]ProductImages",
    "wwwroot[/\\]UserImages",
    "wwwroot[/\\]BranchImages",
    "wwwroot[/\\]CustomerImages",
    "wwwroot[/\\]OnlineOrderHeroImages",
    "wwwroot[/\\]CategoryImages",
    "wwwroot[/\\]DeveloperImages",
    "wwwroot[/\\]ChatVoice"
)

$skipArgs = @()
foreach ($file in $skipFiles) {
    $skipArgs += ("-skip:objectName=filePath,absolutePath=" + $file + "$")
}
foreach ($dir in $skipDirs) {
    $skipArgs += ("-skip:objectName=dirPath,absolutePath=" + $dir)
    $skipArgs += ("-skip:objectName=filePath,absolutePath=" + $dir + "[/\\]")
}

$dest = "contentPath=$websiteName,ComputerName='$serverComputerName',UserName='$serverUsername',Password='$serverPassword',AuthType='Basic'"

Write-Host "Deploying combined API + Angular package to $websiteName"
Write-Host "Source: $source"

& $msdeploy `
    -verb:sync `
    "-source:contentPath=$source" `
    "-dest:$dest" `
    -allowUntrusted `
    -enableRule:AppOffline `
    -enableRule:DoNotDeleteRule `
    -retryAttempts:3 `
    -retryInterval:3000 `
    @skipArgs

if ($LASTEXITCODE -ne 0) {
    throw "msdeploy failed with exit code $LASTEXITCODE"
}

# Upload committed images without deleting files that exist only on the live site.
$imageFolders = @(
    "CompanyImages", "ProductImages", "UserImages", "BranchImages",
    "CustomerImages", "OnlineOrderHeroImages", "CategoryImages",
    "DeveloperImages", "ChatVoice"
)
foreach ($folder in $imageFolders) {
    $imgSource = Join-Path $source ("wwwroot\" + $folder)
    if (-not (Test-Path $imgSource)) {
        continue
    }
    Write-Host ("Syncing image folder: " + $folder)
    $imgDest = "contentPath=$websiteName\wwwroot\$folder,ComputerName='$serverComputerName',UserName='$serverUsername',Password='$serverPassword',AuthType='Basic'"
    & $msdeploy `
        -verb:sync `
        "-source:contentPath=$imgSource" `
        "-dest:$imgDest" `
        -allowUntrusted `
        -enableRule:DoNotDeleteRule `
        -retryAttempts:3 `
        -retryInterval:3000
    if ($LASTEXITCODE -ne 0) {
        throw ("msdeploy image sync failed for " + $folder + ": " + $LASTEXITCODE)
    }
}

Write-Host "Deploy completed successfully."
