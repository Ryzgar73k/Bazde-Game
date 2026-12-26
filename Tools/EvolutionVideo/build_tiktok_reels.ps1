<#
.SYNOPSIS
    Bazde-Game 1080x1920 (9:16) Çok Açılı & Çok Bölümlü TikTok / Reels Tanıtım Videosu Montaj Script'i.
    Tüm Kürtçe metinler birebir Assets/Scripts/Systems/Loc.cs sözlüğünden alınmıştır.
#>
$ErrorActionPreference = "Continue"

$project    = "C:\Users\usayk\Level1"
$capRoot    = Join-Path $project "TikTokReelsCapture"
$workDir    = Join-Path $capRoot "_render"
$outVideo   = Join-Path $capRoot "Bazde_TikTok_Reels_9x16_KU.mp4"
$outSilent  = Join-Path $capRoot "Bazde_TikTok_Reels_9x16_KU_Sessiz.mp4"
$fontPath   = "C\:/Users/usayk/Level1/Assets/Resources/Fonts/BazdeGameFont.ttf"
$logoPath   = Join-Path $project "Assets\Resources\UI\ui_logo_bazde.png"
$sunPath    = Join-Path $project "Assets\Resources\Textures\SkySun21Rays.png"
$sfxDir     = Join-Path $project "Assets\Resources\Audio\SFX"

$ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue).Source
if (-not $ffmpeg) { $ffmpeg = "$env:LOCALAPPDATA\Microsoft\WinGet\Links\ffmpeg.exe" }
if (-not (Test-Path $ffmpeg)) {
    $ffmpeg = (Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Filter "ffmpeg.exe" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
}
if (-not $ffmpeg -or -not (Test-Path $ffmpeg)) { throw "ffmpeg.exe bulunamadi!" }
Write-Host "[FFmpeg] Using: $ffmpeg"

if (Test-Path $workDir) { Remove-Item -Recurse -Force $workDir }
New-Item -ItemType Directory -Force -Path $workDir | Out-Null

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function Make-Clip {
    param(
        [string]$Name,
        [string]$SrcFolder,
        [int]$StartFrame,
        [int]$FrameCount,
        [string]$TitleText,
        [string]$SubText = "",
        [int]$TitleY = 265,
        [string]$TitleColor = "0xFFD633",
        [double]$Speed = 1.0,
        [switch]$PunchZoom
    )

    $outClip = Join-Path $workDir "$Name.mp4"
    $pattern = Join-Path (Join-Path $capRoot $SrcFolder) "frame_%04d.png"

    $titleFile = Join-Path $workDir "${Name}_title.txt"
    [System.IO.File]::WriteAllText($titleFile, $TitleText, $utf8NoBom)
    $titleFileEsc = ($titleFile -replace '\\', '/') -replace ':', '\:'

    $vfParts = @()
    if ($PunchZoom) {
        $vfParts += "scale=1124:1998:flags=lanczos,crop=1080:1920:'(iw-1080)/2':'(ih-1920)/2'"
    }
    $vfParts += "eq=contrast=1.07:saturation=1.15:brightness=0.015"

    if ($Speed -ne 1.0) {
        $pts = [string]::Format([System.Globalization.CultureInfo]::InvariantCulture, "{0:F4}", (1.0 / $Speed))
        $vfParts += "setpts=${pts}*PTS"
    }

    $boxH = if ($SubText) { 148 } else { 94 }
    $boxY = $TitleY - 20
    $vfParts += "drawbox=x=56:y=${boxY}:w=968:h=${boxH}:color=0x0B1020@0.68:t=fill"
    $vfParts += "drawbox=x=56:y=${boxY}:w=968:h=5:color=0xFFD633@0.95:t=fill"
    $vfParts += "drawtext=fontfile='${fontPath}':textfile='${titleFileEsc}':fontcolor=${TitleColor}:fontsize=54:x=(w-text_w)/2:y=${TitleY}:borderw=4:bordercolor=0x0B1020:shadowcolor=black@0.75:shadowx=0:shadowy=4"

    if ($SubText) {
        $subFile = Join-Path $workDir "${Name}_sub.txt"
        [System.IO.File]::WriteAllText($subFile, $SubText, $utf8NoBom)
        $subFileEsc = ($subFile -replace '\\', '/') -replace ':', '\:'
        $subY = $TitleY + 68
        $vfParts += "drawtext=fontfile='${fontPath}':textfile='${subFileEsc}':fontcolor=0xFFFFFF:fontsize=34:x=(w-text_w)/2:y=${subY}:borderw=3:bordercolor=0x0B1020"
    }

    $vfParts += "fps=30,format=yuv420p"
    $vf = $vfParts -join ","

    Write-Host "[Clip] Rendering $Name ($FrameCount frames from $SrcFolder @$StartFrame)..."
    & $ffmpeg -hide_banner -loglevel error -y -framerate 30 -start_number $StartFrame -i $pattern -frames:v $FrameCount -vf $vf -c:v libx264 -preset medium -crf 17 -pix_fmt yuv420p $outClip
    if ($LASTEXITCODE -ne 0) { throw "Clip render failed: $Name" }

    return $outClip
}

# 8 çok açılı, farklı bölümlerden ve farklı tuzaklardan sahne + kapanış kartı
$c1 = Make-Clip -Name "c1_l6_hammer"   -SrcFolder "01_L6_HammerBridge_Front"   -StartFrame 14 -FrameCount 60 -TitleText "TU JÊ BAWER Î?"          -SubText "ASTA 6  •  ŞEFAQA SOR A ZAGROSÊ" -TitleY 250 -TitleColor "0xFFD633" -Speed 1.05
$c2 = Make-Clip -Name "c2_l8_sweeper"  -SrcFolder "04_L8_QuadSweeper_Orbit"    -StartFrame 8  -FrameCount 38 -TitleText "ASTA 8"                  -SubText "KANYONA MIS A ZAGROSÊ"           -TitleY 250 -TitleColor "0xFF6B6B" -PunchZoom
$c3 = Make-Clip -Name "c3_l8_roller"   -SrcFolder "03_L8_RollerSpike_HighDiag" -StartFrame 12 -FrameCount 58 -TitleText "XEFIKA DIRIYAN!"         -SubText "ROJ HAT BERHEVKIRIN"             -TitleY 250 -TitleColor "0xFFD633" -Speed 1.08
$c4 = Make-Clip -Name "c4_l6_side"     -SrcFolder "02_L6_DoubleSaw_Side"       -StartFrame 24 -FrameCount 40 -TitleText "BÊKÊMASÎ!"               -SubText "BIGIHÎJE LUTKEYÊ!"               -TitleY 250 -TitleColor "0x5CF29B" -PunchZoom
$c5 = Make-Clip -Name "c5_l9_moon"     -SrcFolder "05_L9_MoonSpikes_LowHero"   -StartFrame 8  -FrameCount 60 -TitleText "ASTA 9 - HÎV"            -SubText "KRATERÊN HEYVÊ (FEZA)"           -TitleY 250 -TitleColor "0x7CE8FF" -Speed 1.05
$c6 = Make-Clip -Name "c6_l11_maze"    -SrcFolder "06_L11_DarkLabyrinth_Dolly" -StartFrame 5  -FrameCount 48 -TitleText "LABÎRENTA TARÎ"          -SubText "ASTA 11  •  LABÎRENTA SÎK A TARÎ" -TitleY 250 -TitleColor "0xFFB347" -Speed 1.05
$c7 = Make-Clip -Name "c7_l12_summit"  -SrcFolder "08_L12_NewrozSummit_Orbit"  -StartFrame 6  -FrameCount 90 -TitleText "FÎNALA NEWROZÊ"          -SubText "NEWROZ PÎROZ BE!"                -TitleY 250 -TitleColor "0xFFD633" -Speed 1.08
$c8 = Make-Clip -Name "c8_menu"        -SrcFolder "09_MainMenu_Hero"           -StartFrame 1  -FrameCount 66 -TitleText "12 BEŞ  •  TABLOYA LÎDERAN" -SubText "REKORA NÛ!"                   -TitleY 1335 -TitleColor "0xFFD633"

# 9. Kapanış Kartı (2.5 sn)
Write-Host "[Clip] Rendering c9_endcard..."
$cta1File = Join-Path $workDir "cta1.txt"
$cta2File = Join-Path $workDir "cta2.txt"
$cta3File = Join-Path $workDir "cta3.txt"
[System.IO.File]::WriteAllText($cta1File, "HEMÛ ASTAN BIXILÎSÎNE!", $utf8NoBom)
[System.IO.File]::WriteAllText($cta2File, "BILÎZE (ASTA 1)", $utf8NoBom)
[System.IO.File]::WriteAllText($cta3File, "ANDROID  •  PC", $utf8NoBom)
$cta1Esc = ($cta1File -replace '\\', '/') -replace ':', '\:'
$cta2Esc = ($cta2File -replace '\\', '/') -replace ':', '\:'
$cta3Esc = ($cta3File -replace '\\', '/') -replace ':', '\:'

$c9 = Join-Path $workDir "c9_endcard.mp4"
$endFilter = "[1:v]scale=760:-1,format=rgba,colorchannelmixer=aa=0.18[sunbg];" +
             "[2:v]scale=780:-1,format=rgba[logo];" +
             "[0:v][sunbg]overlay=(W-w)/2:(H-h)/2-140[bg1];" +
             "[bg1][logo]overlay=(W-w)/2:430[bg2];" +
             "[bg2]drawbox=x=140:y=1030:w=800:h=106:color=0x28B85F@0.95:t=fill," +
             "drawbox=x=140:y=1030:w=800:h=6:color=0xFFD633@1.0:t=fill," +
             "drawtext=fontfile='${fontPath}':textfile='${cta2Esc}':fontcolor=0xFFFFFF:fontsize=54:x=(w-text_w)/2:y=1054:borderw=3:bordercolor=0x0B1020," +
             "drawtext=fontfile='${fontPath}':textfile='${cta1Esc}':fontcolor=0xFFD633:fontsize=46:x=(w-text_w)/2:y=920:borderw=4:bordercolor=0x0B1020," +
             "drawtext=fontfile='${fontPath}':textfile='${cta3Esc}':fontcolor=0xD8E2F2:fontsize=38:x=(w-text_w)/2:y=1185:borderw=3:bordercolor=0x0B1020," +
             "fade=t=out:st=2.15:d=0.35,format=yuv420p[vout]"

& $ffmpeg -hide_banner -loglevel error -y -f lavfi -i "color=c=0x0E1526:s=1080x1920:r=30:d=2.5" -loop 1 -i $sunPath -loop 1 -i $logoPath `
    -filter_complex $endFilter -map "[vout]" -t 2.5 -c:v libx264 -preset medium -crf 17 -pix_fmt yuv420p $c9
if ($LASTEXITCODE -ne 0) { throw "Endcard render failed" }

# Süreleri ölç
$ffprobe = Join-Path (Split-Path $ffmpeg) "ffprobe.exe"
$clips = @($c1, $c2, $c3, $c4, $c5, $c6, $c7, $c8, $c9)
$durs = @()
foreach ($c in $clips) {
    $d = & $ffprobe -v error -show_entries format=duration -of default=noprint_wrappers=1:nokey=1 $c
    $durs += [double]::Parse($d.Trim(), [System.Globalization.CultureInfo]::InvariantCulture)
}
Write-Host "[Durations] $($durs -join ', ')"

# Dinamik TikTok xfade geçişleri
$fade = 0.20
$transitions = @("zoomin", "wipeleft", "slideleft", "fadewhite", "slideup", "fadewhite", "smoothleft", "fade")
$inArgs = @()
foreach ($c in $clips) { $inArgs += @("-i", $c) }

$xfParts = @()
$prev = "[0:v]"
$offset = $durs[0] - $fade
$cutTimes = @(0.0)

for ($i = 1; $i -lt $clips.Count; $i++) {
    $cutTimes += $offset
    $nextIn = "[$($i):v]"
    $outLbl = if ($i -eq $clips.Count - 1) { "[vfinal]" } else { "[vx$($i)]" }
    $offStr = [string]::Format([System.Globalization.CultureInfo]::InvariantCulture, "{0:F3}", $offset)
    $fdStr  = [string]::Format([System.Globalization.CultureInfo]::InvariantCulture, "{0:F3}", $fade)
    $tr     = $transitions[$i - 1]
    $xfParts += "${prev}${nextIn}xfade=transition=${tr}:duration=${fdStr}:offset=${offStr}${outLbl}"
    $prev = $outLbl
    $offset += ($durs[$i] - $fade)
}

$totalDur = $offset + $fade
$videoOnly = Join-Path $workDir "video_only.mp4"
Write-Host "[Stitch] Joining $($clips.Count) clips (total ~$([math]::Round($totalDur, 2))s)..."
& $ffmpeg -hide_banner -loglevel error -y @inArgs -filter_complex ($xfParts -join ";") -map "[vfinal]" -c:v libx264 -preset medium -crf 17 -pix_fmt yuv420p -movflags +faststart $videoOnly
if ($LASTEXITCODE -ne 0) { throw "Video stitch failed" }

# Oyun içi gerçek SFX miksajı
$sfxWhoosh  = Join-Path $sfxDir "sfx_fall_whoosh.ogg"
$sfxHit     = Join-Path $sfxDir "sfx_cylinder_bounce.ogg"
$sfxSun     = Join-Path $sfxDir "sfx_sun_collect.ogg"
$sfxJump    = Join-Path $sfxDir "sfx_jump_high.ogg"
$sfxBoost   = Join-Path $sfxDir "sfx_boost_gate.ogg"
$sfxSplash  = Join-Path $sfxDir "sfx_water_splash.ogg"
$sfxFire    = Join-Path $sfxDir "sfx_fireworks.ogg"
$sfxVictory = Join-Path $sfxDir "sfx_finale_victory.ogg"

$t0 = [int]($cutTimes[0] * 1000) + 350
$t1 = [int]($cutTimes[1] * 1000) + 180
$t2 = [int]($cutTimes[2] * 1000) + 550
$t3 = [int]($cutTimes[3] * 1000) + 150
$t4 = [int]($cutTimes[4] * 1000) + 250
$t5 = [int]($cutTimes[5] * 1000) + 200
$t6 = [int]($cutTimes[6] * 1000) + 200
$t7 = [int]($cutTimes[7] * 1000) + 100

$audioFilter = "[1:a]adelay=${t0}|${t0},volume=0.85[a1];" +
               "[2:a]adelay=${t1}|${t1},volume=0.92[a2];" +
               "[3:a]adelay=${t2}|${t2},volume=0.90[a3];" +
               "[4:a]adelay=${t3}|${t3},volume=0.85[a4];" +
               "[5:a]adelay=${t4}|${t4},volume=0.90[a5];" +
               "[6:a]adelay=${t5}|${t5},volume=0.78[a6];" +
               "[7:a]adelay=${t6}|${t6},volume=0.95[a7];" +
               "[8:a]adelay=${t7}|${t7},volume=0.88[a8];" +
               "[a1][a2][a3][a4][a5][a6][a7][a8]amix=inputs=8:duration=longest:normalize=0,alimiter=limit=0.92[aout]"

Write-Host "[Audio] Mixing game SFX -> $outVideo"
& $ffmpeg -hide_banner -loglevel error -y -i $videoOnly `
    -i $sfxWhoosh -i $sfxHit -i $sfxSun -i $sfxJump -i $sfxBoost -i $sfxSplash -i $sfxFire -i $sfxVictory `
    -filter_complex $audioFilter -map "0:v" -map "[aout]" `
    -c:v copy -c:a aac -b:a 192k -shortest -movflags +faststart $outVideo
if ($LASTEXITCODE -ne 0) { throw "Final audio/video mux failed" }

Copy-Item -Force $videoOnly $outSilent

Write-Host "`n[DONE] Final video ready: $outVideo"
Write-Host "[DONE] Silent version ready: $outSilent"
& $ffprobe -v error -select_streams v:0 -show_entries stream=width,height,r_frame_rate,codec_name -show_entries format=duration,size -of default=noprint_wrappers=1 $outVideo
