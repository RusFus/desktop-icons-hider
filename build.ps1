$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'Не найден компилятор C# из состава .NET Framework.'
}

# --- Значок приложения -----------------------------------------------------
Add-Type -AssemblyName System.Drawing

if (-not ('StockIconExtractor' -as [type])) {
    Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class StockIconExtractor {
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern int SHDefExtractIcon(string file, int index, uint flags, out IntPtr large, out IntPtr small, uint size);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern int ExtractIconEx(string file, int index, out IntPtr large, out IntPtr small, int count);
    [DllImport("user32.dll")]
    public static extern bool DestroyIcon(IntPtr handle);
}
"@
}

# Индекс 94 в shell32.dll — выбранная стандартная иконка Windows.
$shell32 = Join-Path $env:WINDIR 'System32\shell32.dll'
$large = [IntPtr]::Zero
$small = [IntPtr]::Zero
$extracted = 1

$requested = [uint32](256 -bor (256 -shl 16))
$extracted = [StockIconExtractor]::SHDefExtractIcon(
    $shell32, 94, 0, [ref]$large, [ref]$small, $requested)

if ($extracted -ne 0 -or $large -eq [IntPtr]::Zero) {
    $fallbackLarge = [IntPtr]::Zero
    $fallbackSmall = [IntPtr]::Zero
    $n = [StockIconExtractor]::ExtractIconEx(
        $shell32, 94, [ref]$fallbackLarge, [ref]$fallbackSmall, 1)
    if ($n -gt 0 -and $fallbackLarge -ne [IntPtr]::Zero) {
        $large = $fallbackLarge
        $small = $fallbackSmall
        $extracted = 0
    }
}

$source = New-Object System.Drawing.Bitmap -ArgumentList 256, 256, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($source)
$graphics.Clear([System.Drawing.Color]::Transparent)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$rect = New-Object System.Drawing.Rectangle -ArgumentList 0, 0, 256, 256

if ($extracted -eq 0 -and $large -ne [IntPtr]::Zero) {
    $icon = [System.Drawing.Icon]::FromHandle($large)
    $graphics.DrawIcon($icon, $rect)
    $icon.Dispose()
} else {
    $graphics.DrawIcon([System.Drawing.SystemIcons]::Application, $rect)
}
$graphics.Dispose()

# Собираем многоразмерный .ico (PNG-кадры) из одного исходника.
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = New-Object System.Collections.ArrayList
foreach ($size in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap -ArgumentList $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.DrawImage($source, 0, 0, $size, $size)
    $g.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    [void]$images.Add($ms.ToArray())
    $ms.Dispose()
}

$iconPath = Join-Path $root 'icon.ico'
$stream = [System.IO.File]::Create($iconPath)
$writer = New-Object System.IO.BinaryWriter($stream)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)

$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $size = $sizes[$i]
    $dim = if ($size -ge 256) { 0 } else { $size }
    $writer.Write([byte]$dim)
    $writer.Write([byte]$dim)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]$images[$i].Length)
    $writer.Write([uint32]$offset)
    $offset += $images[$i].Length
}

foreach ($bytes in $images) { $writer.Write($bytes) }
$writer.Flush()
$writer.Close()

$source.Dispose()
if ($large -ne [IntPtr]::Zero) { [void][StockIconExtractor]::DestroyIcon($large) }
if ($small -ne [IntPtr]::Zero) { [void][StockIconExtractor]::DestroyIcon($small) }

# --- Сборка ----------------------------------------------------------------
$source = Join-Path $root 'DesktopIconsHider.cs'
$outputs = @('Скрытие ярлыков.exe', 'DesktopIconsHider.exe')

foreach ($name in $outputs) {
    $output = Join-Path $root $name

    & $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/win32icon:$iconPath" `
        "/out:$output" `
        /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
        "$source"

    if ($LASTEXITCODE -ne 0) {
        throw "Сборка не удалась (код $LASTEXITCODE)."
    }

    Write-Host "Готово: $output"
}
