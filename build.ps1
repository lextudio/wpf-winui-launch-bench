#requires -Version 7.0
# Publishes the variants into out/<name>. NativeAOT needs the C++ build tools of Visual Studio.
param([string[]]$Only)
$ErrorActionPreference = 'Stop'
$env:PATH += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer" # vswhere, for the native linker
$variants = [ordered]@{
    'winui-naot'    = @('winui/winui.csproj', '-p:Platform=x64', '-p:PublishAot=true')
    'winui-naot-fd' = @('winui/winui.csproj', '-p:Platform=x64', '-p:PublishAot=true', '-p:WindowsAppSDKSelfContained=false')
    'winui-r2r'     = @('winui/winui.csproj', '-p:Platform=x64', '--self-contained', 'false', '-p:PublishReadyToRun=true')
    'winui-jit'     = @('winui/winui.csproj', '-p:Platform=x64', '--self-contained', 'false', '-p:PublishReadyToRun=false')
    'oa-naot'       = @('oa/oa.csproj', '-p:PublishAot=true')
    'oa-r2r'        = @('oa/oa.csproj', '--self-contained', 'false', '-p:PublishReadyToRun=true')
    'oa-jit'        = @('oa/oa.csproj', '--self-contained', 'false', '-p:PublishReadyToRun=false')
    'wpf-r2r'       = @('wpf/wpf.csproj', '--self-contained', 'false', '-p:PublishReadyToRun=true')
    'wpf-jit'       = @('wpf/wpf.csproj', '--self-contained', 'false', '-p:PublishReadyToRun=false')
}
foreach ($name in $variants.Keys) {
    if ($Only -and $name -notin $Only) { continue }
    $project, [string[]]$options = $variants[$name]
    Write-Host "== $name"
    dotnet publish "$PSScriptRoot/src/$project" -c Release -r win-x64 @options -o "$PSScriptRoot/out/$name" -v q
    if ($LASTEXITCODE -ne 0) { throw "$name failed." }
}
dotnet build "$PSScriptRoot/src/drv/drv.csproj" -c Release -v q
if ($LASTEXITCODE -ne 0) { throw 'The timer failed to build.' }
