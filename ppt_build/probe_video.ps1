$path = 'C:\Users\14763\Desktop\KeMuEr - L1_Tutorial - Windows, Mac, Linux - Unity 2022.3.62f3 _DX11_ 2026-11-23 15-02-55.mp4'
$sh = New-Object -ComObject Shell.Application
$folder = $sh.Namespace((Split-Path $path))
$item = $folder.ParseName((Split-Path $path -Leaf))
$out = @()
for ($i = 0; $i -lt 330; $i++) {
    $name = $folder.GetDetailsOf($null, $i)
    $val = $folder.GetDetailsOf($item, $i)
    if ($name -and $val) { $out += ("{0} = {1}" -f $name, $val) }
}
$out | Out-File -FilePath 'D:\FYP\KeMuEr\ppt_build\video_meta.txt' -Encoding utf8
Write-Output ("props=" + $out.Count)
