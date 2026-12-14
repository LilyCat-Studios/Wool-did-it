
$ErrorActionPreference = "Stop"

# Configuration
$project = $PSScriptRoot
$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe"
$reporterDll = Join-Path $project "Tools\UnityPerformanceBenchmarkReporter_1_2_0\UnityPerformanceBenchmarkReporter.dll"

# Check dependencies
if (!(Test-Path $unityExe)) {
    throw "Unity Editor not found: $unityExe"
}

if (!(Test-Path $reporterDll)) {
    throw "Benchmark Reporter not found: $reporterDll"
}

# Select feature
Write-Host "`n=== Unity Performance Benchmarking ===" -ForegroundColor Cyan

do {
    $feature = Read-Host "Feature name (e.g. grass-density)"
    $feature = $feature.Trim() -replace '[^a-zA-Z0-9_-]', '-'
} while ([string]::IsNullOrWhiteSpace($feature))

# Select test mode
Write-Host "`nSelect test mode:"
Write-Host "1. PlayMode (Unity Editor)"
Write-Host "2. Player (StandaloneWindows64)"

do {
    $modeChoice = Read-Host "Choice"
} while ($modeChoice -notin @("1", "2"))

if ($modeChoice -eq "1") {
    $testPlatform = "PlayMode"
    $modeName = "PlayMode"
}
else {
    $testPlatform = "StandaloneWindows64"
    $modeName = "StandaloneWindows64"
}

# Prepare directories
$workDir = Join-Path $project "PerformanceBenchmarks\Local\$feature\$modeName"
New-Item -ItemType Directory -Force $workDir | Out-Null

$baseline = Join-Path $workDir "baseline.xml"
$after = Join-Path $workDir "after.xml"
$reportDir = Join-Path $workDir "Report"

Write-Host "`nFeature: $feature"
Write-Host "Mode:    $modeName"
Write-Host "Results: $workDir"

# Run Unity performance tests
function Invoke-Benchmark($stage) {
    $xmlPath = Join-Path $workDir "$stage.xml"
    $jsonPath = Join-Path $workDir "$stage-performance.json"
    $logPath = Join-Path $workDir "$stage-unity.log"

    Write-Host "`nRunning $stage performance tests..." -ForegroundColor Cyan

    $arguments = @(
        "-projectPath", $project
        "-runTests"
        "-testPlatform", $testPlatform
        "-testCategory", "Performance"
        "-testResults", $xmlPath
        "-perfTestResults", $jsonPath
        "-logFile", $logPath
    )

    & $unityExe @arguments

    if ($LASTEXITCODE -ne 0) {
        Write-Warning "Unity exited with code $LASTEXITCODE. Check $logPath"
        return
    }

    if (!(Test-Path $xmlPath)) {
        Write-Warning "Test results XML was not generated. Check $logPath"
        return
    }

    Write-Host "Results saved to $xmlPath" -ForegroundColor Green
}

# Interactive menu
while ($true) {
    Write-Host "`n=== Benchmark Menu ===" -ForegroundColor Cyan
    Write-Host "1. Create baseline (before changes)"
    Write-Host "2. Run benchmark (after changes)"
    Write-Host "3. Generate comparison report"
    Write-Host "4. Exit"

    $choice = Read-Host "`nChoose an action"

    switch ($choice) {
        "1" {
            if (Test-Path $baseline) {
                $confirm = Read-Host "Baseline already exists. Overwrite? (y/n)"
                if ($confirm -ne "y") { break }
            }

            Invoke-Benchmark "baseline"
        }

        "2" {
            if (!(Test-Path $baseline)) {
                Write-Warning "No baseline found. Create a baseline first."
                break
            }

            Invoke-Benchmark "after"
        }

        "3" {
            if (!(Test-Path $baseline) -or !(Test-Path $after)) {
                Write-Warning "Both baseline.xml and after.xml are required."
                break
            }

            Write-Host "`nGenerating comparison report..." -ForegroundColor Cyan

            dotnet $reporterDll `
                --baseline="$baseline" `
                --results="$after" `
                --reportdirpath="$reportDir"

            if ($LASTEXITCODE -eq 0) {
                Write-Host "Report generated in $reportDir" -ForegroundColor Green
            }
        }

        "4" {
            Write-Host "Exiting."
            break
        }

        default {
            Write-Warning "Invalid option."
        }
    }

    if ($choice -eq "4") { break }
}
