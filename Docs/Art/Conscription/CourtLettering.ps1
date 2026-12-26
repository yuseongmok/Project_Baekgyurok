# Galmuri 2.40.3 (https://github.com/quiple/galmuri), SIL OFL 1.1.
# Run from project root. Preserve the Lines texture GUID and original 768 x 56 slots.
param([switch]$Yard)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
if(!$Yard){
$lines=Get-Content "$PSScriptRoot/Lines.txt" -Encoding utf8
$names='','관리관','판결관','망자','관리관','판결관','판결관','망자','이현','관리관','이현','판결관','판결관','이현','판결관','이현','판결관','이현','판결관','판결관','이현','관리관'
}else{
 $cue=Select-String -Path 'Assets/Baekgyurok/Playground/YardLesson.cs' -Encoding utf8 -Pattern '^\s*\([\d.]+f,([01]),"([^"]+)"'
 $lines=@($cue|ForEach-Object {$_.Matches[0].Groups[2].Value})
 $names=@($cue|ForEach-Object {if($_.Matches[0].Groups[1].Value -eq '0'){'강림'}else{'이현'}})
 if(!$lines.Count -or $lines.Count*56 -gt 2048){throw 'Invalid yard dialogue count'}
}
if($lines.Count -ne $names.Count){throw 'Update the dialogue cue table and nameplates'}
function Read-BitmapFont($size,$text){
 $glyphs=@{}
 $src=[IO.File]::ReadAllText("$PSScriptRoot/Galmuri/Galmuri$size.bdf")
 foreach($char in $text.ToCharArray()){
  $code=[int]$char
  if($glyphs.ContainsKey($code)){continue}
  $entry=[regex]::Match($src,"(?m)^ENCODING $code\r?\nSWIDTH .*\nDWIDTH (\d+) .*\nBBX (\d+) (\d+) (-?\d+) (-?\d+)\r?\nBITMAP\r?\n([0-9A-Fa-f\r\n]*)ENDCHAR")
  if(!$entry.Success){throw "Missing $char in Galmuri$size"}
  $v=$entry.Groups
  $glyphs[$code]=@{step=[int]$v[1].Value;w=[int]$v[2].Value;h=[int]$v[3].Value;left=[int]$v[4].Value;bottom=[int]$v[5].Value;rows=($v[6].Value.Trim() -split '\r?\n')}
 }
 return $glyphs
}
$body=Read-BitmapFont 11 ($lines -join '')
$labels=Read-BitmapFont 9 ($names -join '')
$atlas=[Drawing.Bitmap]::new(768,(56*$lines.Count))
function Write-Run($text,$font,$base,$start,$label){
 $x=$start
 $highlight=[regex]::Match($text,'300년|삼백 년|망자 의무 복무|환생|형벌|잠깐')
 for($k=0;$k -lt $text.Length;$k++){
  $ch=$text[$k];$glyph=$font[[int]$ch]
  $color=if(!$label -and $highlight.Success -and $k -ge $highlight.Index -and $k -lt ($highlight.Index+$highlight.Length)){[Drawing.Color]::Cyan}else{[Drawing.Color]::White}
  for($j=0;$j -lt $glyph.h;$j++){
   $row=$glyph.rows[$j];$bits=[Convert]::ToInt32($row,16)
   $v=$(if($label){10}else{13})-$glyph.bottom-$glyph.h+$j
   for($i=0;$i -lt $glyph.w;$i++){
    if($bits -band (1 -shl (4*$row.Length-1-$i))){
     $u=$x+$glyph.left+$i
     if($v -lt 0 -or $v -ge 16 -or $u -lt $x -or $u -ge ($x+$glyph.step)){throw "Clipped $ch $u $v"}
     $atlas.SetPixel($u,($base+$v),$color)
    }
   }
  }
  if(!$label){
   # Metadata uses alpha for exact advances and pause classes.
   $pause=if($ch -eq ' '){1}elseif($ch -eq '…'){6}elseif(',.?!'.Contains([string]$ch)){4}else{2}
   $atlas.SetPixel($k,($base+18),[Drawing.Color]::FromArgb($glyph.step,255,255,255))
   $atlas.SetPixel($k,($base+19),[Drawing.Color]::FromArgb($pause,255,255,255))
  }
  $x+=$glyph.step
 }
 return $x-$start
}
for($n=0;$n -lt $lines.Count;$n++){
 $y=$n*56
 $w=Write-Run $lines[$n] $body $y 0 $false
 $nw=Write-Run $names[$n] $labels $y 384 $true
 if($w -gt 376 -or $nw -gt 44){throw "Overflow $n"}
 $atlas.SetPixel(0,($y+20),[Drawing.Color]::FromArgb($nw,255,255,255))
}
$outputName=if($Yard){"YardLines"}else{"Lines"}
$atlas.Save("$pwd/Assets/Baekgyurok/Art/Conscription/$outputName.png",[Drawing.Imaging.ImageFormat]::Png)
$atlas.Dispose()
