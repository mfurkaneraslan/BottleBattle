# Exports the iOS Xcode project with the local Unity editor, uploads it to a
# draft (private) GitHub release and starts the TestFlight workflow.
# Usage (from the project root): powershell -File ios-ci\upload-xcode-project.ps1
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.20f1\Editor\Unity.exe"
$repo = "mfurkaneraslan/BottleBattle"
$buildNumber = (Get-Date).ToUniversalTime().ToString("yyMMddHHmm")
$tag = "ios-build-$buildNumber"
$out = Join-Path $root "Builds\iOS"
$archive = Join-Path $root "Builds\xcode-project.tar.gz"

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
Write-Host "Exporting Xcode project (build $buildNumber)..."
& $unity -batchmode -quit -projectPath $root -buildTarget iOS `
    -executeMethod BottleBattleEditor.BuildPreview.BuildIOS `
    -customBuildPath $out -iosBuildNumber $buildNumber `
    -logFile (Join-Path $root "Builds\ios-export.log") | Out-Null
if ($LASTEXITCODE -ne 0 -or -not (Test-Path (Join-Path $out "Unity-iPhone.xcodeproj"))) {
    throw "Unity export failed, see Builds\ios-export.log"
}

# Importer scripts add iOS overrides to some .meta files; keep the tree clean.
git -C $root checkout -- Assets/Resources 2>$null

if (Test-Path $archive) { Remove-Item $archive -Force }
tar -czf $archive -C $out .
if ($LASTEXITCODE -ne 0) { throw "tar failed" }

Write-Host "Uploading to draft release $tag..."
gh release create $tag $archive -R $repo --draft --title "iOS build $buildNumber" --notes "Xcode project for TestFlight (private draft)."
if ($LASTEXITCODE -ne 0) { throw "release upload failed" }

gh workflow run ios-testflight.yml -R $repo --ref main -f release_tag=$tag
if ($LASTEXITCODE -ne 0) { throw "workflow start failed" }
Write-Host "Started. Follow it at https://github.com/$repo/actions/workflows/ios-testflight.yml"
