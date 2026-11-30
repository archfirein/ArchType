param([ValidatePattern('^v\d+\.\d+\.\d+$')][string]$Version='v1.0.0')
$ErrorActionPreference='Stop'
$root=if($PSScriptRoot){$PSScriptRoot}else{(Get-Location).Path}
$out=Join-Path $root 'artifacts'
$dist=Join-Path $out 'release'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
& ([scriptblock]::Create((Get-Content -LiteralPath (Join-Path $root 'verify.ps1') -Raw))) -ArtifactRoot $out
$builds=@()
foreach($arch in @('x64','arm64','x86')) {
    $directory=Join-Path $out $arch
    $info=Get-Content -LiteralPath (Join-Path $directory 'build-info.json') -Raw | ConvertFrom-Json
    $builds+=$info
    $stage=Join-Path $root ('.tools/package-'+$arch+'-'+[Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $stage | Out-Null
    Copy-Item -LiteralPath (Join-Path $directory 'ArchType.exe') -Destination $stage
    $runtime=if($arch -eq 'arm64'){'Windows 11 on ARM with .NET Framework 4.8.1.'}else{'Windows 10/11 with .NET Framework 4.8 or later.'}
    @("ArchType $Version - Windows $arch",'',"Requirements: $runtime",'', 'Open ArchType.exe. No browser, account, or internet connection is required.','F8: focus mode. F11: fullscreen. Esc: return.','Choose a practice/interface language from the language menu.','Select your matching system keyboard/IME separately.','Builds are unsigned. ARM64 has not been executed on ARM64 hardware.','',('Validation: '+$info.testResult),'https://github.com/archfirein/ArchType') | Set-Content -LiteralPath (Join-Path $stage 'README.txt') -Encoding UTF8
    [IO.Compression.ZipFile]::CreateFromDirectory($stage,(Join-Path $dist ("ArchType-$Version-win-$arch.zip")))
    Copy-Item -LiteralPath (Join-Path $directory 'ArchType-Setup.exe') -Destination (Join-Path $dist ("ArchType-Setup-$arch.exe"))
}
Push-Location $root
try{git archive --format=zip ('--output='+(Join-Path $dist ("ArchType-$Version-source.zip"))) HEAD;if($LASTEXITCODE -ne 0){throw 'Source archive failed'}}finally{Pop-Location}
$builds | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $dist 'BUILD-INFO.json') -Encoding UTF8
Copy-Item -LiteralPath (Join-Path $root 'docs/VALIDATION.md') -Destination $dist
Copy-Item -LiteralPath (Join-Path $root 'docs/LANGUAGE-AUDIT.csv') -Destination $dist
$reports=Join-Path $root ('.tools/reports-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $reports | Out-Null
foreach($arch in @('x64','x86')){Copy-Item -LiteralPath (Join-Path $out ($arch+'/test-results.txt')) -Destination (Join-Path $reports ($arch+'-test-results.txt'))}
[IO.Compression.ZipFile]::CreateFromDirectory($reports,(Join-Path $dist 'Test-Reports.zip'))
Get-ChildItem -LiteralPath $dist -File | Where-Object Name -ne 'SHA256SUMS.txt' | Sort-Object Name | ForEach-Object {(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+$_.Name} | Set-Content -LiteralPath (Join-Path $dist 'SHA256SUMS.txt') -Encoding ASCII
Write-Output "Release assets prepared: $dist"
