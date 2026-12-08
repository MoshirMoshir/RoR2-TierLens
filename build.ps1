# Builds TierLens.dll against the installed game and BepInEx, then packs a Thunderstore zip.
# Uses the .NET SDK's bundled C# compiler directly, so no NuGet packages are needed.
param(
    [string]$Game = "E:\Steam870EVO\steamapps\common\Risk of Rain 2\Risk of Rain 2_Data\Managed",
    [string]$ModProfile = "$env:APPDATA\r2modmanPlus-local\RiskOfRain2\profiles\VanillaQoL\BepInEx",
    [string]$BepInEx = "$ModProfile\core",
    [string]$RiskOfOptions = "$ModProfile\plugins\Rune580-Risk_Of_Options\RiskOfOptions\RiskOfOptions.dll"
)
$ErrorActionPreference = "Stop"
$sdk = (dotnet --list-sdks | Select-Object -Last 1) -replace '^(\S+) \[(.+)\]$', '$2\$1'
$csc = "$sdk\Roslyn\bincore\csc.dll"
$out = "$PSScriptRoot\bin"
$pkg = "$PSScriptRoot\package"
Remove-Item $pkg -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $out, $pkg | Out-Null

$refs = @(
    "$Game\mscorlib.dll", "$Game\netstandard.dll", "$Game\System.dll", "$Game\System.Core.dll",
    "$Game\UnityEngine.dll", "$Game\UnityEngine.CoreModule.dll", "$Game\UnityEngine.UI.dll", "$Game\UnityEngine.UIModule.dll",
    "$Game\UnityEngine.TextRenderingModule.dll", "$Game\UnityEngine.ImageConversionModule.dll", "$Game\Unity.TextMeshPro.dll",
    "$Game\Unity.Addressables.dll", "$Game\Unity.ResourceManager.dll", "$Game\com.unity.multiplayer-hlapi.Runtime.dll",
    "$Game\HGCSharpUtils.dll", "$Game\RoR2.dll",
    "$BepInEx\BepInEx.dll", "$BepInEx\0Harmony.dll", $RiskOfOptions
) | ForEach-Object { "-r:$_" }

dotnet $csc -nologo -noconfig -nostdlib -target:library -optimize+ -langversion:latest -deterministic `
    "-out:$out\TierLens.dll" "-resource:$PSScriptRoot\icon.png,icon.png" `
    "-resource:$PSScriptRoot\data\grades.default.txt,TierLens.grades.default.txt" `
    @refs (Get-ChildItem "$PSScriptRoot\src\*.cs").FullName
if ($LASTEXITCODE -ne 0) { throw "compile failed" }

Copy-Item "$out\TierLens.dll", "$PSScriptRoot\manifest.json", "$PSScriptRoot\README.md", "$PSScriptRoot\CHANGELOG.md", "$PSScriptRoot\icon.png", "$PSScriptRoot\LICENSE" $pkg -Force
$version = (Get-Content "$PSScriptRoot\manifest.json" -Raw | ConvertFrom-Json).version_number
$zip = "$PSScriptRoot\Moshir-TierLens-$version.zip"
Compress-Archive -Path "$pkg\*" -DestinationPath $zip -Force
"built: $zip"
