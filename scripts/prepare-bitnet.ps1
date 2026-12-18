# Không tự tải checkpoint. Người dùng cung cấp mô hình chính thức và kiểm tra quyền.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$ModelFile)
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$root=(Get-Location).Path
$lock=(Get-Content upstream.lock.json -Raw | ConvertFrom-Json).bitnet
$model=(Resolve-Path $ModelFile).Path
if((Get-FileHash $model -Algorithm SHA256).Hash.ToLowerInvariant() -ne $lock.model_sha256){throw 'Sai SHA-256 của mô hình.'}
if((Split-Path $model -Leaf) -ne $lock.model_file){throw 'Giữ đúng tên tệp mô hình trong manifest.'}
$dir=Join-Path $root '.deps/BitNet'
if(Test-Path $dir){throw 'Thư mục BitNet đã tồn tại. Kiểm tra thủ công trước khi biên dịch lại.'}
New-Item -ItemType Directory -Force (Split-Path $dir -Parent)|Out-Null
git clone --no-checkout $lock.repo $dir
if($LASTEXITCODE){throw 'Không lấy được mã nguồn BitNet.'}
git -C $dir checkout --detach $lock.commit
if($LASTEXITCODE -or (git -C $dir rev-parse HEAD).Trim() -ne $lock.commit){throw 'Sai commit BitNet.'}
git -C $dir submodule update --init --recursive
if($LASTEXITCODE){throw 'Không lấy được phụ thuộc BitNet.'}
Push-Location $dir
try {
    # Môi trường Python và phụ thuộc theo hướng dẫn upstream, không nằm trong runtime FreeMouse.
    python setup_env.py -md (Split-Path $model -Parent) -q i2_s
    if($LASTEXITCODE){throw 'BitNet build thất bại.'}
    Get-ChildItem -Path build -Recurse -Filter llama-cli.exe | Select-Object FullName
} finally {Pop-Location}
