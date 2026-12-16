$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
$previous = $env:PWFAUTH_SECRET
try {
    $env:PWFAUTH_SECRET = $null
    $package = 'vendor/PWFAuth.1.11.1.nupkg'
    $expected = ((Get-Content vendor/SHA256SUMS.txt -First 1) -split '\s+')[0]
    if ((Get-FileHash $package -Algorithm SHA256).Hash -ne $expected) { throw 'SDK checksum mismatch' }
    dotnet build tests/Smoke.csproj -c Release
    if ($LASTEXITCODE) { throw 'Build failed' }
    & ./tests/bin/Release/net8.0-windows/Smoke.exe
    if ($LASTEXITCODE) { throw 'UI tests failed' }
    foreach ($project in 'PwfAuthConsoleClient','PwfAuthCSharpClient') {
        $framework = if ($project -eq 'PwfAuthConsoleClient') { 'net8.0' } else { 'net481' }
        $file = (Get-ChildItem "$project/*.*proj" -File).FullName
        dotnet build $file -c Release
        if ($LASTEXITCODE) { throw "Build failed for $project" }
        $exe = "./$project/bin/Release/$framework/$project.exe"
        $help = & $exe --help | Out-String
        if ($LASTEXITCODE -or $help -notmatch '1\.11\.1' -or $help -notmatch 'add-ons') { throw 'Help failed' }
        $fake = 'a' * 64
        $result = @($fake,'file','move','NO','trial','NO','quit') | & $exe | Out-String
        if ($LASTEXITCODE -or $result.Contains($fake) -or $result -notmatch 'Sign in first' -or
            ($result -split 'Type YES').Length -ne 3 -or $result -match 'Request failed') { throw "$project command checks failed" }
        Write-Output "$project offline checks passed."
    }
}
finally {
    $env:PWFAUTH_SECRET = $previous
    Pop-Location
}
