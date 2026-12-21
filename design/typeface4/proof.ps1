Add-Type -AssemblyName PresentationCore, PresentationFramework
$face=[Windows.Media.GlyphTypeface]::new([Uri]::new("$pwd/EightBit.ttf"))
$face.FamilyNames
Write-Output ("Glyphs {0}, baseline {1}, height {2}" -f $face.GlyphCount,$face.Baseline,$face.Height)
$font=[Windows.Media.FontFamily]::new([Uri]::new("$pwd/"),"./#EightBit")
$panel=[Windows.Controls.Canvas]::new()
$panel.Width=1060; $panel.Height=570
$panel.Background=[Windows.Media.BrushConverter]::new().ConvertFromString("#18212f")
function RenderLetters([string]$txt,[int]$x,[int]$y,[int]$n,[string]$color="#FFFFFF"){
 $t=[Windows.Controls.TextBlock]::new()
 $t.FontFamily=$font;$t.FontSize=$n;$t.Text=$txt;$t.Foreground=[Windows.Media.BrushConverter]::new().ConvertFromString($color)
 [Windows.Media.TextOptions]::SetTextFormattingMode($t,[Windows.Media.TextFormattingMode]::Display)
 [Windows.Media.TextOptions]::SetTextRenderingMode($t,[Windows.Media.TextRenderingMode]::Grayscale)
 [Windows.Controls.Canvas]::SetTop($t,$y);[Windows.Controls.Canvas]::SetLeft($t,$x)
 $panel.Children.Add($t) | Out-Null
}
RenderLetters "8to1" 20 12 48 "#FD873C"
RenderLetters "Minecraft  /  Java Edition" 214 20 40
RenderLetters "Главная   Версии   Каталог модов   Мои сборки   Настройки" 20 95 24
RenderLetters "Поиск по номеру версии  /  Снапшоты, бета и альфа   ·   Сохранить   →" 20 139 16
RenderLetters "Лёгкий режим     Громкость: 85%     Тёмная     Светлая     Свернуть    Закрыть" 20 171 16
RenderLetters "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ" 20 218 32 "#fdac54"
RenderLetters "абвгдеёжзийклмнопрстуфхцчшщъыьэюя" 20 267 32
RenderLetters "ABCDEFGHIJKLMNOPQRSTUVWXYZ    0123456789" 20 318 32 "#fdac54"
RenderLetters "abcdefghijklmnopqrstuvwxyz       8to1" 20 366 32
RenderLetters "«Два мира. Один портал.»   Папка для новых профилей    Горячие клавиши" 20 424 16
RenderLetters "Fabric API   ·   Мои профили   ·   1.21.1  /  20%  #1  ±   8:1    8to1   «Привет!»   № 23" 20 457 16
RenderLetters "Проверка 14 px   ·   Звуки приложения    /    «Тёплый»    +   8to1" 20 490 14
RenderLetters "Проверка 18 px   ·   Звуки приложения    /    «Тёплый»    +   8to1" 20 520 18
$size=[Windows.Size]::new(1060,570)
$panel.Measure($size)
$panel.Arrange([Windows.Rect]::new($size))
$panel.UpdateLayout()
$bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(1060,570,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$bitmap.Render($panel)
$encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$stream=[IO.File]::Create("$pwd/Specimen.png")
try{$encoder.Save($stream)}finally{$stream.Dispose()}
