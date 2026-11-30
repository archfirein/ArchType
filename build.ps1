param(
    [ValidateSet('all','x64','x86','arm64')][string]$Architecture='all',
    [switch]$RunTests
)
$ErrorActionPreference='Stop'
$root=if($PSScriptRoot){$PSScriptRoot}else{(Get-Location).Path}
$toolRoot=Join-Path $root '.tools'
$artifacts=Join-Path $root 'artifacts'
New-Item -ItemType Directory -Path $toolRoot,$artifacts -Force | Out-Null

foreach($dependency in (Get-Content -LiteralPath (Join-Path $root 'dependencies.lock.json') -Raw | ConvertFrom-Json)) {
    $archive=Join-Path $toolRoot ('archives/'+$dependency.name+'.zip')
    $directory=Join-Path $toolRoot $dependency.name
    if(!(Test-Path -LiteralPath $archive)) {
        New-Item -ItemType Directory -Path (Split-Path $archive) -Force | Out-Null
        Invoke-WebRequest -Uri $dependency.url -OutFile $archive -UseBasicParsing
    }
    if((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $dependency.sha256){throw "Dependency checksum mismatch: $($dependency.name)"}
    if(!(Test-Path -LiteralPath (Join-Path $directory '.extracted'))) {
        Expand-Archive -LiteralPath $archive -DestinationPath $directory -Force
        'verified' | Set-Content -LiteralPath (Join-Path $directory '.extracted')
    }
}
$compiler=Join-Path $toolRoot 'compiler/tasks/net472/csc.exe'
$assets=Join-Path $root 'src/ArchType/Assets'
$appSources=@(Get-ChildItem -LiteralPath (Join-Path $root 'src/ArchType') -Filter *.cs -File | ForEach-Object {$_.FullName})
$architectures=if($Architecture -eq 'all'){@('x64','x86','arm64')}else{@($Architecture)}
foreach($arch in $architectures) {
    $framework=if($arch -eq 'arm64'){'4.8.1'}else{'4.8'}
    $package=if($arch -eq 'arm64'){'net481'}else{'net48'}
    $references=Join-Path $toolRoot ($package+'/build/.NETFramework/v'+$framework)
    $out=Join-Path $artifacts $arch
    New-Item -ItemType Directory -Path $out -Force | Out-Null
    foreach($file in @('ArchType.ico','archfire.png','branding-source.png','keyboard-data.txt')){Copy-Item -LiteralPath (Join-Path $assets $file) -Destination $out -Force}
    Copy-Item -LiteralPath (Join-Path $assets 'branding-frames') -Destination $out -Recurse -Force
    $targetInfo=Join-Path $out 'TargetFramework.cs'
    ('[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v'+$framework+'", FrameworkDisplayName=".NET Framework '+$framework+'")]
') | Set-Content -LiteralPath $targetInfo -Encoding UTF8
    $common=@('/nologo','/noconfig','/nostdlib+','/deterministic+','/optimize+','/preferreduilang:en-US',('/platform:'+$arch))
    foreach($reference in @('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','Microsoft.CSharp')){$common+=('/reference:'+(Join-Path $references ($reference+'.dll')))}
    $resources=@(('/win32icon:'+(Join-Path $assets 'ArchType.ico')),('/resource:'+(Join-Path $assets 'archfire.png')+',archfire.png'),('/resource:'+(Join-Path $assets 'ArchType.ico')+',archtype.ico'),('/resource:'+(Join-Path $assets 'keyboard-data.txt')+',keyboard-data.txt'))
    $app=Join-Path $out 'ArchType.exe'
    & $compiler @common @resources /target:winexe ('/out:'+$app) ('/win32manifest:'+(Join-Path $assets 'app.manifest')) @appSources $targetInfo
    if($LASTEXITCODE -ne 0){throw "Application build failed: $arch"}
    & $compiler @common /target:winexe ('/out:'+(Join-Path $out 'ArchType-Setup.exe')) ('/win32icon:'+(Join-Path $assets 'ArchType.ico')) ('/resource:'+$app+',ArchType.exe') (Join-Path $root 'src/Installer/Installer.cs') $targetInfo
    if($LASTEXITCODE -ne 0){throw "Setup build failed: $arch"}
    $test=Join-Path $out 'ArchType.Tests.exe'
    & $compiler @common @resources /target:exe /main:Tests ('/out:'+$test) @appSources (Join-Path $root 'tests/Tests.cs') $targetInfo
    if($LASTEXITCODE -ne 0){throw "Test build failed: $arch"}
    $status='Not run'
    if($RunTests) {
        $native=$env:PROCESSOR_ARCHITECTURE
        $canRun=($arch -eq 'x86') -or ($arch -eq 'x64' -and $native -eq 'AMD64') -or ($arch -eq 'arm64' -and $native -eq 'ARM64')
        if($canRun) {
            Push-Location $out
            try{& $test > test-results.txt;if($LASTEXITCODE -ne 0){throw "Tests failed: $arch"};$status=Get-Content -LiteralPath 'test-results.txt' -Tail 1;Write-Output "$arch : $status"}finally{Pop-Location}
        }else{Write-Output "Tests not run for $arch on $native; a matching machine is required."}
    }
    [pscustomobject]@{architecture=$arch;framework=$framework;testResult=$status;appSha256=(Get-FileHash -LiteralPath $app).Hash;setupSha256=(Get-FileHash -LiteralPath (Join-Path $out 'ArchType-Setup.exe')).Hash} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'build-info.json') -Encoding UTF8
}
Write-Output "Build completed: $artifacts"
