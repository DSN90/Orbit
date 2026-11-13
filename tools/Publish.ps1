$ErrorActionPreference = 'Stop'
$repositoryDirectory = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$projectPath = Join-Path $repositoryDirectory 'DeskHider\DeskHider.csproj'
$publishDirectory = Join-Path $repositoryDirectory 'artifacts\publish'
$releaseDirectory = Join-Path $repositoryDirectory 'release'

dotnet publish $projectPath -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o $publishDirectory
if ($LASTEXITCODE -ne 0) { throw 'Orbit publish failed.' }

[System.IO.Directory]::CreateDirectory($releaseDirectory) | Out-Null
$executable = Join-Path $releaseDirectory 'Orbit.exe'
Copy-Item -LiteralPath (Join-Path $publishDirectory 'Orbit.exe') -Destination $executable -Force
$checksum = (Get-FileHash -LiteralPath $executable -Algorithm SHA256).Hash.ToLowerInvariant()
[System.IO.File]::WriteAllText((Join-Path $releaseDirectory 'SHA256SUMS.txt'), "$checksum  Orbit.exe`n", [System.Text.UTF8Encoding]::new($false))
Write-Output 'Published release/Orbit.exe and release/SHA256SUMS.txt.'
