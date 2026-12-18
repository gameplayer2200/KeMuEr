$src = "D:\FYP\KeMuEr\ea_ppt\deck.pptx"
$dst = "D:\FYP\KeMuEr\ea_ppt\render"
$ppt = New-Object -ComObject PowerPoint.Application
$deck = $ppt.Presentations.Open($src, $true, $false, $false)
for ($i = 1; $i -le $deck.Slides.Count; $i++) {
  $p = Join-Path $dst ("slide{0:d2}.png" -f $i)
  $deck.Slides.Item($i).Export($p, "PNG", 1600, 900)
}
$deck.Close()
$ppt.Quit()
Write-Output "done"
