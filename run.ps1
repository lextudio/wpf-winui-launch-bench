#requires -Version 7.0
# Times every variant found in out/. Leave the machine alone while it runs: the windows open on the desktop.
param([int]$Rounds = 20, [string]$Output = "$PSScriptRoot/results/new.csv", [string[]]$Only)
$apps = @(Get-ChildItem "$PSScriptRoot/out" -Directory | Where-Object { -not $Only -or $_.Name -in $Only } |
    ForEach-Object { "$($_.Name)=$((Get-ChildItem $_.FullName -Filter Lt*.exe | Select-Object -First 1).FullName)" })
& "$PSScriptRoot/src/drv/bin/Release/net11.0-windows/drv.exe" $Rounds $Output @apps
