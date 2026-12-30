param(
    [string]$OutputPath = (Join-Path $PSScriptRoot 'bin\Shoot-Setup.exe'),
    [string]$AppPath
)

$ErrorActionPreference = 'Stop'
if (-not $AppPath) {
    $AppPath = Join-Path $PSScriptRoot 'bin\Shoot.exe'
    & (Join-Path $PSScriptRoot 'Build.ps1') -OutputPath $AppPath -Test
}
$payload = (Resolve-Path -LiteralPath $AppPath).Path
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
if ([String]::Equals($output, $payload, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'O instalador e o aplicativo precisam de nomes diferentes.'
}
$compiler = @(
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) { throw 'Não foi encontrado o compilador do .NET Framework no Windows.' }
$null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output))
$icon = Join-Path $PSScriptRoot 'Assets\Shoot.ico'
$installer = Join-Path $PSScriptRoot 'Installer'
$resources = foreach ($language in 'pt-BR', 'en', 'es') {
    "/resource:$(Join-Path $installer "Licenses\$language.txt"),Shoot.License.$language"
}
$sources = @(Get-ChildItem -LiteralPath $installer -Filter '*.cs' -File | Select-Object -ExpandProperty FullName)
$sources += Join-Path $PSScriptRoot 'App\ReleaseVersion.cs'
$sources += Join-Path $PSScriptRoot 'Windows\ChoiceSelector.cs'
$sources += Join-Path $PSScriptRoot 'Windows\ShootCheckBox.cs'
$sources += Join-Path $PSScriptRoot 'Windows\ShootTheme.cs'
$sources += Join-Path $PSScriptRoot 'Windows\NativeDialogCaption.cs'
$sources += Join-Path $PSScriptRoot 'Windows\NativeFileDialog.cs'
$manifest = Join-Path $installer 'Installer.manifest'
& $compiler /nologo /target:winexe /codepage:65001 /optimize+ "/win32icon:$icon" "/win32manifest:$manifest" "/out:$output" "/resource:$payload,Shoot.Payload" $resources $sources
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar o instalador ($LASTEXITCODE)." }
Write-Output $output
