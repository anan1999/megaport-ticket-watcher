param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $version = '1.0.3405.78'
    $expected = 'D035807B2AABA871E8C014759626F566E96934E6CE6F0587056EE81D5228C373'
    $package = 'build\cache\webview2.zip'
    $sdk = 'build\cache\sdk'
    $out = 'build\Megaport'
    New-Item -ItemType Directory -Force -Path 'build\cache',$out | Out-Null
    if (!(Test-Path -LiteralPath $package)) {
        Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile $package
    }
    if ((Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash -ne $expected) { throw 'Unexpected WebView2 SDK checksum' }
    Expand-Archive -LiteralPath $package -DestinationPath $sdk -Force
    $core = 'Microsoft.Web.WebView2.Core.dll'
    $forms = 'Microsoft.Web.WebView2.WinForms.dll'
    Copy-Item -LiteralPath "$sdk\lib\net462\$core","$sdk\lib\net462\$forms","$sdk\runtimes\win-x64\native\WebView2Loader.dll","$sdk\NOTICE.txt","$sdk\LICENSE.txt" -Destination $out -Force
    & $compiler /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:$out\Megaport.exe" /resource:src\Check.js,Check.js "/r:$out\$core" "/r:$out\$forms" /r:System.Security.dll src\Watcher.cs src\Mail.cs src\PollSchedule.cs
    if ($LASTEXITCODE -ne 0) { throw 'Compile failed' }
    if ($Test) {
        & node tests\check.test.js
        if ($LASTEXITCODE -ne 0) { throw 'Page tests failed' }
        foreach ($suite in 'ScheduleTests','MailTests') {
            & $compiler /nologo /codepage:65001 "/out:build\$suite.exe" "tests\$suite.cs" src\PollSchedule.cs src\Mail.cs
            if ($LASTEXITCODE -ne 0) { throw 'Test compile failed' }
            & ".\build\$suite.exe"
            if ($LASTEXITCODE -ne 0) { throw "$suite failed" }
        }
    }
    Write-Output "Built $out\Megaport.exe"
} finally {
    Pop-Location
}
