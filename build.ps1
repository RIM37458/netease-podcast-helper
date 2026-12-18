$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'Release\程序'))
    & "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:Wave.ico /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:Release\启动器.exe Core.cs Media.cs Desk.cs
    if ($LASTEXITCODE -ne 0) { throw '编译失败' }
    Copy-Item -LiteralPath '使用说明.txt' -Destination 'Release'
    Copy-Item -LiteralPath 'separate.py','组件说明.txt' -Destination 'Release\程序'
} finally {
    Pop-Location
}
