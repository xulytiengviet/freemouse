# Chạy trong PowerShell của Visual Studio 2022. Không chạy với quyền Administrator.
[CmdletBinding()]
param([switch]$LocalRights)
$ErrorActionPreference = 'Stop'
if (-not $LocalRights) { throw 'Xác nhận bạn được phép biên dịch CDCABI cục bộ bằng -LocalRights. Không phát hành lại DLL khi chưa có quyền.' }
Set-Location (Split-Path $PSScriptRoot -Parent)
$root = (Get-Location).Path
$lock = Get-Content upstream.lock.json -Raw | ConvertFrom-Json
function Run([string]$Exe, [string[]]$Arguments) {
    & $Exe @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Lệnh biên dịch thất bại: $Exe ($LASTEXITCODE)" }
}
function GetPinned([object]$Entry,[string]$Dir) {
    $fresh = -not (Test-Path $Dir)
    if ($fresh) {
        Run git @('clone','--no-checkout',$Entry.repo,$Dir)
    }
    if ((& git -C $Dir remote get-url origin).Trim() -ne $Entry.repo) { throw "Sai nguồn: $Dir" }
    if (-not $fresh -and (& git -C $Dir status --porcelain)) { throw "Nguồn có sửa đổi: $Dir" }
    Run git @('-C',$Dir,'fetch','origin',$Entry.commit)
    Run git @('-C',$Dir,'checkout','--detach',$Entry.commit)
    if ((& git -C $Dir rev-parse HEAD).Trim() -ne $Entry.commit) { throw "Sai commit: $Dir" }
}
$deps = Join-Path $root '.deps'
New-Item -ItemType Directory -Force $deps | Out-Null
$dd = Join-Path $deps 'DeskDive'
$cdc = Join-Path $deps 'CDCABI'
GetPinned $lock.deskdive $dd
GetPinned $lock.cdcabi $cdc
# Win32 direct motor + giao thức MCP gốc, không fork hay đổi hành vi.
Run cargo @('build','--manifest-path',"$dd/Cargo.toml",'--release','--locked','--target','x86_64-pc-windows-msvc')
Run cargo @('test','--manifest-path',"$dd/Cargo.toml",'--locked','--target','x86_64-pc-windows-msvc','--test','mcp_suite')
Run cmake @('-S','native','-B','build/native','-A','x64',"-DCDCABI_ROOT=$cdc")
Run cmake @('--build','build/native','--config','Release')
Run ctest @('--test-dir','build/native','-C','Release','--output-on-failure')
Run dotnet @('publish','app/FreeMouse.csproj','-c','Release','-r','win-x64','--self-contained','false','-o','dist/FreeMouse')
$dest=Join-Path $root 'dist/FreeMouse'
Copy-Item 'build/native/Release/freemouse_native.dll' $dest -Force
Copy-Item "$dd/target/x86_64-pc-windows-msvc/release/deskdive.exe" $dest -Force
New-Item -ItemType Directory -Force "$dest/licenses/DeskDive" | Out-Null
Copy-Item "$dd/LICENSE-MIT","$dd/LICENSE-APACHE","$dd/NOTICE","$dd/THIRD_PARTY_LICENSES" "$dest/licenses/DeskDive" -Recurse -Force
Copy-Item upstream.lock.json,README.md "$dest" -Force
Copy-Item "$cdc/THIRD_PARTY.md" "$dest/licenses/CDCABI-THIRD_PARTY.md" -Force
$p=Start-Process -FilePath "$dest/FreeMouse.exe" -ArgumentList '--self-test' -NoNewWindow -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "Tự kiểm tra WinForms thất bại: $($p.ExitCode)" }
Get-ChildItem $dest -File | Select-Object Name,Length | Format-Table
Write-Host "Xong bản biên dịch cục bộ: $dest/FreeMouse.exe"
Write-Host 'Không phát hành gói này ra ngoài khi chưa hoàn tất quyền CDCABI.'
