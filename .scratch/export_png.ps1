$ErrorActionPreference = "Stop"
$root = "C:\Users\xiaoming\Downloads\KeMuEr"
$out  = Join-Path $root ".scratch\ppt-shots"
Remove-Item -Recurse -Force $out -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $out | Out-Null

$ppt = New-Object -ComObject PowerPoint.Application
try {
    $deck = Join-Path $root "科目二项目汇报.pptx"
    $pres = $ppt.Presentations.Open($deck, $true, $false, $false)   # ReadOnly, Untitled=false, WithWindow=false
    $n = $pres.Slides.Count
    for ($i = 1; $i -le $n; $i++) {
        $p = Join-Path $out ("p{0:D2}.png" -f $i)
        $pres.Slides.Item($i).Export($p, "PNG", 1440, 810)
    }
    $pres.Close()
    Write-Output "SLIDES=$n"
} finally {
    $ppt.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($ppt) | Out-Null
}
Get-ChildItem $out | ForEach-Object { "$($_.Name) $($_.Length)" }
