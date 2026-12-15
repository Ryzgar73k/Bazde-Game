<#
.SYNOPSIS
    Bazde-Game GitHub Gelişim Videosu FFmpeg Montaj Script'i.
    EvolutionCaptures/<NN_Tarih_Baslik>/frame_0001..0090.png klasörlerini okur,
    her birine alt bant (tarih + sürüm etiketi) ekler ve yumuşak xfade geçişleriyle
    tek bir 1080p MP4 gelişim videosuna dönüştürür.
#>
param(
    [string]$CapturesDir = "EvolutionCaptures",
    [string]$OutputFile = "EvolutionCaptures/BazdeGame_Evolution.mp4",
    [string]$MusicFile = "",
    [int]$Fps = 30,
    [double]$FadeDuration = 0.45
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $CapturesDir)) {
    Write-Error "Klasör bulunamadı: $CapturesDir. Önce Unity'de EvolutionCaptureTool ile kareleri yakalayın."
    exit 1
}

$folders = Get-ChildItem -Path $CapturesDir -Directory | Sort-Object Name
if ($folders.Count -lt 2) {
    Write-Error "En az 2 kilometre taşı klasörü gerekli (bulunan: $($folders.Count))."
    exit 1
}

$tempDir = Join-Path $CapturesDir "_clips"
New-Item -ItemType Directory -Force -Path $tempDir | Out-Null

$clipPaths = @()
$clipDurations = @()

foreach ($dir in $folders) {
    $frames = Get-ChildItem -Path $dir.FullName -Filter "frame_*.png" | Sort-Object Name
    if ($frames.Count -eq 0) { continue }

    # Klasör adından etiket üret: "01_2026-11-14_Ilk_Prototip" -> "2026-11-14  |  Ilk Prototip"
    $cleanLabel = ($dir.Name -replace '^\d+_', '') -replace '_', ' '
    $safeLabel = $cleanLabel -replace ':', '\:' -replace "'", ""

    $clipOut = Join-Path $tempDir "$($dir.Name).mp4"
    $pattern = Join-Path $dir.FullName "frame_%04d.png"

    $drawtext = "drawbox=x=0:y=ih-110:w=iw:h=110:color=0x0d1220@0.72:t=fill," +
                "drawtext=fontfile='C\:/Windows/Fonts/segoeuib.ttf':text='$safeLabel':fontcolor=0xffd633:fontsize=42:x=56:y=h-74:shadowcolor=black:shadowx=2:shadowy=2"

    Write-Host "[FFmpeg] Klip oluşturuluyor: $($dir.Name) ($($frames.Count) kare)"
    & ffmpeg -y -framerate $Fps -i $pattern -vf $drawtext -c:v libx264 -pix_fmt yuv420p -crf 18 $clipOut
    if ($LASTEXITCODE -ne 0) { throw "FFmpeg klip hatası: $($dir.Name)" }

    $clipPaths += $clipOut
    $clipDurations += ($frames.Count / [double]$Fps)
}

if ($clipPaths.Count -lt 2) {
    Write-Error "Geçerli klip sayısı yetersiz."
    exit 1
}

# xfade zinciri kur
$inputArgs = @()
foreach ($c in $clipPaths) { $inputArgs += @("-i", $c) }

$filterParts = @()
$prevLabel = "[0:v]"
$offset = $clipDurations[0] - $FadeDuration

for ($i = 1; $i -lt $clipPaths.Count; $i++) {
    $nextIn = "[$($i):v]"
    $outLabel = if ($i -eq $clipPaths.Count - 1) { "[vout]" } else { "[v$($i)]" }
    $offsetStr = [string]::Format([System.Globalization.CultureInfo]::InvariantCulture, "{0:F3}", $offset)
    $fadeStr   = [string]::Format([System.Globalization.CultureInfo]::InvariantCulture, "{0:F3}", $FadeDuration)
    $filterParts += "${prevLabel}${nextIn}xfade=transition=fade:duration=${fadeStr}:offset=${offsetStr}${outLabel}"
    $prevLabel = $outLabel
    $offset += ($clipDurations[$i] - $FadeDuration)
}

$filterComplex = $filterParts -join ";"

if ($MusicFile -and (Test-Path $MusicFile)) {
    & ffmpeg -y @inputArgs -i $MusicFile -filter_complex $filterComplex -map "[vout]" -map "$($clipPaths.Count):a" -c:v libx264 -pix_fmt yuv420p -crf 18 -c:a aac -b:a 192k -shortest $OutputFile
} else {
    & ffmpeg -y @inputArgs -filter_complex $filterComplex -map "[vout]" -c:v libx264 -pix_fmt yuv420p -crf 18 $OutputFile
}

if ($LASTEXITCODE -ne 0) { throw "FFmpeg final birleştirme başarısız." }
Write-Host "`n[OK] Gelişim videosu hazır -> $OutputFile"
