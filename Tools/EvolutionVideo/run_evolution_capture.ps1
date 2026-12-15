<#
.SYNOPSIS
    Bazde-Game 9 Kilometre Tasi Otomatik Gelisim Videosu Yakalama & Montaj Script'i.
    Tek bir yeniden kullanilabilir git worktree (../Bazde-Evo) icinde 9 commit'i gezer,
    her birinde EvolutionCaptureTool ile ayni sabit aci 3sn (90 kare, 1080p) yakalar,
    ardindan FFmpeg ile hem tam gelisim videosunu hem de Ilk vs Final Before/After videosunu uretir.
#>
param(
    [string]$UnityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe",
    [string]$WorktreePath = "..\Bazde-Evo",
    [string]$OutRoot = "",
    [string]$MusicFile = "",
    [switch]$SkipExisting
)

$ErrorActionPreference = "Stop"

$repoRoot = (Get-Location).Path
if (-not $OutRoot) { $OutRoot = Join-Path $repoRoot "EvolutionCaptures" }
New-Item -ItemType Directory -Force -Path $OutRoot | Out-Null

$absWorktree = [System.IO.Path]::GetFullPath((Join-Path $repoRoot $WorktreePath))
$toolSrc = Join-Path $repoRoot "Assets\Scripts\Editor\EvolutionCaptureTool.cs"

if (-not (Test-Path $UnityExe)) { throw "Unity.exe bulunamadi: $UnityExe" }
if (-not (Test-Path $toolSrc)) { throw "EvolutionCaptureTool.cs bulunamadi: $toolSrc" }

$milestones = @(
    @{ Commit = "b072841"; Tag = "01_2026-11-14_Ilk_Prototip" },
    @{ Commit = "c97ee2d"; Tag = "02_2026-11-21_KayKit_Yeniden_Kurulum" },
    @{ Commit = "0065fff"; Tag = "03_2026-11-25_Zagros_Daglari" },
    @{ Commit = "50a07ff"; Tag = "04_2026-11-27_Stilize_Dalga_Deniz" },
    @{ Commit = "926a1bc"; Tag = "05_2026-11-29_21_Isinli_Gunes" },
    @{ Commit = "16a76e1"; Tag = "06_2026-12-01_BazdeHero_Karakteri" },
    @{ Commit = "a9136db"; Tag = "07_2026-12-03_Ana_Menu_ve_Gunesler" },
    @{ Commit = "99d2d2a"; Tag = "08_2026-12-12_LowPoly_Su_ve_Kayalar" },
    @{ Commit = "HEAD";    Tag = "09_2026-12-15_v0.7.2_Final" }
)

try {
    if (-not (Test-Path $absWorktree)) {
        Write-Host "[Evo] Worktree olusturuluyor -> $absWorktree"
        & git worktree add --detach $absWorktree $milestones[0].Commit
        if ($LASTEXITCODE -ne 0) { throw "git worktree add basarisiz" }
    }

    foreach ($m in $milestones) {
        $tagDir = Join-Path $OutRoot $m.Tag
        if ($SkipExisting -and (Test-Path (Join-Path $tagDir "frame_0090.png"))) {
            Write-Host "[Evo] Atlandi (zaten mevcut): $($m.Tag)"
            continue
        }

        Write-Host "`n[Evo] === $($m.Tag) ($($m.Commit)) ==="
        Push-Location $absWorktree
        try {
            & git checkout --force --detach $m.Commit
            if ($LASTEXITCODE -ne 0) { throw "git checkout basarisiz: $($m.Commit)" }
            & git clean -fd Assets/Scripts/Editor/EvolutionCaptureTool.cs 2>$null
        } finally {
            Pop-Location
        }

        $editorDir = Join-Path $absWorktree "Assets\Scripts\Editor"
        New-Item -ItemType Directory -Force -Path $editorDir | Out-Null
        Copy-Item -Force $toolSrc (Join-Path $editorDir "EvolutionCaptureTool.cs")

        $logFile = Join-Path $OutRoot "_log_$($m.Tag).txt"
        Write-Host "[Evo] Unity batchmode kare yakalama basliyor..."
        $proc = Start-Process -FilePath $UnityExe -ArgumentList @(
            "-batchmode", "-quit",
            "-projectPath", "`"$absWorktree`"",
            "-executeMethod", "EvolutionCaptureTool.CaptureFromCommandLine",
            "-evoTag", "`"$($m.Tag)`"",
            "-evoScene", "`"Assets/Scenes/Level1.unity`"",
            "-evoOutDir", "`"$OutRoot`"",
            "-logFile", "`"$logFile`""
        ) -Wait -PassThru

        if ($proc.ExitCode -ne 0 -or -not (Test-Path (Join-Path $tagDir "frame_0090.png"))) {
            Write-Warning "[Evo] UYARI: $($m.Tag) yakalanamadi (Exit=$($proc.ExitCode)). Log: $logFile"
        } else {
            Write-Host "[Evo] Tamamlandi: $($m.Tag) (90 kare)"
        }
    }

    Write-Host "`n[Evo] FFmpeg montaji baslatiliyor..."
    $buildScript = Join-Path $repoRoot "Tools\EvolutionVideo\build_evolution_video.ps1"
    if ($MusicFile -and (Test-Path $MusicFile)) {
        & pwsh -File $buildScript -CapturesDir $OutRoot -OutputFile (Join-Path $OutRoot "BazdeGame_Evolution.mp4") -MusicFile $MusicFile
    } else {
        & pwsh -File $buildScript -CapturesDir $OutRoot -OutputFile (Join-Path $OutRoot "BazdeGame_Evolution.mp4")
    }

    # Bonus: Ilk Prototip vs Final Split-Screen Wipe Before/After (4sn)
    $firstClip = Join-Path $OutRoot "_clips\$($milestones[0].Tag).mp4"
    $lastClip  = Join-Path $OutRoot "_clips\$($milestones[-1].Tag).mp4"
    if ((Test-Path $firstClip) -and (Test-Path $lastClip)) {
        $baOut = Join-Path $OutRoot "BazdeGame_BeforeAfter.mp4"
        Write-Host "[Evo] Bonus Before/After (Wipe) videosu uretiliyor..."
        & ffmpeg -y -i $firstClip -i $lastClip -filter_complex "[0:v][1:v]xfade=transition=wipeleft:duration=1.2:offset=1.0[v]" -map "[v]" -c:v libx264 -pix_fmt yuv420p -crf 18 $baOut
        if ($LASTEXITCODE -eq 0) { Write-Host "[OK] Before/After hazir -> $baOut" }
    }
} finally {
    Write-Host "`n[Evo] Worktree temizlenmiyor (tekrar calistirmalarda Library cache hizlandirir)."
    Write-Host "      Silmek istersen: git worktree remove --force `"$absWorktree`""
}
