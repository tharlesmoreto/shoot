param(
    [string]$OutputPath = (Join-Path $PSScriptRoot 'bin\Shoot.exe'),
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
$compiler = @(
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) { throw 'Não foi encontrado o compilador do .NET Framework no Windows.' }

$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
$null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output))
$icon = Join-Path $PSScriptRoot 'Assets\Shoot.ico'
$sources = foreach ($folder in 'App', 'Capture', 'Dialogs', 'Windows') {
    Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot $folder) -Filter '*.cs' -File |
        Select-Object -ExpandProperty FullName
}

& $compiler /nologo /target:winexe /codepage:65001 /optimize+ "/win32icon:$icon" "/out:$output" $sources
if ($LASTEXITCODE -ne 0) { throw "Falha de compilação ($LASTEXITCODE)." }
if ($Test) {
    $process = Start-Process -FilePath $output -ArgumentList '--test' -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw 'O teste de recorte e gravação em PNG falhou.' }
    Write-Output 'Teste de recorte e PNG concluído.'
}
Write-Output $output
