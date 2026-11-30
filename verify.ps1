param([string]$ArtifactRoot)
$ErrorActionPreference='Stop'
$root=if($PSScriptRoot){$PSScriptRoot}else{(Get-Location).Path}
if(!$ArtifactRoot){$ArtifactRoot=Join-Path $root 'artifacts'}
function Read-PE([string]$File) {
    $bytes=[IO.File]::ReadAllBytes($File)
    $pe=[BitConverter]::ToInt32($bytes,0x3c)
    if([BitConverter]::ToUInt32($bytes,$pe) -ne 0x4550){throw "Invalid PE: $File"}
    $machine=[BitConverter]::ToUInt16($bytes,$pe+4)
    $count=[BitConverter]::ToUInt16($bytes,$pe+6)
    $opt=$pe+24;$optSize=[BitConverter]::ToUInt16($bytes,$pe+20)
    $magic=[BitConverter]::ToUInt16($bytes,$opt)
    $directories=$opt+$(if($magic -eq 0x20b){112}else{96})
    $sections=for($i=0;$i -lt $count;$i++){$s=$opt+$optSize+$i*40;[pscustomobject]@{rva=[BitConverter]::ToUInt32($bytes,$s+12);size=[Math]::Max([BitConverter]::ToUInt32($bytes,$s+8),[BitConverter]::ToUInt32($bytes,$s+16));raw=[BitConverter]::ToUInt32($bytes,$s+20)}}
    function Offset([uint32]$rva){foreach($s in $sections){if($rva -ge $s.rva -and $rva -lt $s.rva+$s.size){return [int]($s.raw+$rva-$s.rva)}};throw 'Unmapped RVA'}
    $cli=Offset ([BitConverter]::ToUInt32($bytes,$directories+14*8))
    $resourceRva=[BitConverter]::ToUInt32($bytes,$cli+24)
    [pscustomobject]@{machine=$machine;magic=$magic;flags=[BitConverter]::ToUInt32($bytes,$cli+16);bytes=$bytes;resourceOffset=$(if($resourceRva){Offset $resourceRva}else{0})}
}
$sha=[Security.Cryptography.SHA256]::Create()
try {
    foreach($item in @(@('x86',0x14c,0x10b),@('x64',0x8664,0x20b),@('arm64',0xaa64,0x20b))) {
        $arch=$item[0];$directory=Join-Path $ArtifactRoot $arch
        $app=Read-PE (Join-Path $directory 'ArchType.exe');$setup=Read-PE (Join-Path $directory 'ArchType-Setup.exe')
        foreach($pe in @($app,$setup)){if($pe.machine -ne $item[1] -or $pe.magic -ne $item[2] -or !($pe.flags -band 1)){throw "Incorrect PE/CLR target: $arch"}}
        if($arch -eq 'x86' -and !($app.flags -band 2)){throw 'x86 must require the 32-bit CLR'}
        $length=[BitConverter]::ToInt32($setup.bytes,$setup.resourceOffset)
        $payload=New-Object byte[] $length;[Buffer]::BlockCopy($setup.bytes,$setup.resourceOffset+4,$payload,0,$length)
        $payloadHash=[BitConverter]::ToString($sha.ComputeHash($payload)).Replace('-','')
        $appHash=(Get-FileHash -LiteralPath (Join-Path $directory 'ArchType.exe')).Hash
        if($payloadHash -ne $appHash){throw "Installer payload does not match application: $arch"}
        Write-Output "PASS $arch PE machine, CLR flags and exact installer payload ($appHash)"
    }
}finally{$sha.Dispose()}
