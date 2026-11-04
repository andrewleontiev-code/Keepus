$ErrorActionPreference = "Stop"

$projectPath = Join-Path $PSScriptRoot "Keepus.csproj"
$outputPath = Join-Path $PSScriptRoot "artifacts\keepus-win-x64"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
	Write-Error ".NET SDK not found. Install the .NET 10 SDK and try again."
	exit 1
}

& dotnet publish $projectPath `
	--configuration Release `
	--runtime win-x64 `
	--self-contained false `
	--output $outputPath `
	/p:UseAppHost=true `
	/p:PublishSingleFile=true `
	/p:IncludeNativeLibrariesForSelfExtract=true

if ($LASTEXITCODE -ne 0) {
	exit $LASTEXITCODE
}

Write-Host "Keepus published to: $outputPath"