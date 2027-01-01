$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    New-Item -ItemType Directory -Force out | Out-Null
    & $compiler /nologo /target:winexe /platform:x64 /win32icon:build\wheel.ico /resource:build\wheel.ico,wheel.ico /resource:build\pause.ico,pause.ico /out:out\滚轮助手.exe Assistant.cs
    if ($LASTEXITCODE) { throw 'Assistant build failed' }
    & $compiler /nologo /target:winexe /platform:x64 /out:out\滚轮检测.exe Wheel.cs
    if ($LASTEXITCODE) { throw 'Detector build failed' }
    # 95 downward events (9 double steps) and 6 short reverse pulses.
    $events = for ($i=1; $i -le 101; $i++) {
        $delta = if ($i -in 4,12,13,35,54,76) {120} elseif ($i -le 9 -or $i -eq 10) {-240} else {-120}
        "$i,$($i*10),10,$delta"
    }
    $events | Set-Content out\sample.csv -Encoding ascii
    foreach ($exe in '滚轮检测','滚轮助手') {
        $arg = if ($exe -eq '滚轮助手') {'test out\sample.csv'} else {'test'}
        $p = Start-Process "out\$exe.exe" -ArgumentList $arg -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -Wait -PassThru
        if ($p.ExitCode -ne 0) { throw "$exe failed ($($p.ExitCode))" }
        Write-Output "$exe OK"
    }
} finally { Pop-Location }
