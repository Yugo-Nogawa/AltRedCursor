$ErrorActionPreference = "Stop"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$src = Join-Path $PSScriptRoot "Program.cs"
$out = Join-Path $PSScriptRoot "AltRedCursor.exe"

& $csc /nologo /target:winexe /platform:anycpu /out:$out /r:System.Windows.Forms.dll /r:System.Drawing.dll $src

if ($LASTEXITCODE -eq 0) {
    Write-Host "Build OK -> $out"
} else {
    Write-Host "Build FAILED (exit $LASTEXITCODE)"
    exit $LASTEXITCODE
}
