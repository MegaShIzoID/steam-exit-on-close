$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFile((Join-Path $PSScriptRoot 'SteamExitOnClose.exe'))
$type = $assembly.GetType('SteamExitOnClose', $true)
$thread = [Threading.Thread]::CurrentThread
$previous = $thread.CurrentUICulture
$expected = @{
    ru = @('Выход из Steam по крестику', 'Запускать вместе с Windows', 'Завершить утилиту', 'Steam Exit on Close — пауза')
    en = @('Exit Steam on close', 'Start with Windows', 'Quit utility', 'Steam Exit on Close — paused')
}

try {
    foreach ($language in 'ru-RU', 'ru-KZ', 'en-US', 'de-DE', 'kk-KZ', 'ja-JP') {
        $thread.CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo($language)
        $context = [Activator]::CreateInstance($type, $true)
        try {
            $icon = $type.GetField('tray', [Reflection.BindingFlags]'NonPublic,Instance').GetValue($context)
            $items = $icon.ContextMenuStrip.Items
            $items[0].Checked = $false
            $actual = @($items[0].Text, $items[1].Text, $items[3].Text, $icon.Text)
            $key = if ($language -like 'ru-*') { 'ru' } else { 'en' }
            if (($actual -join '|') -cne ($expected[$key] -join '|')) { throw "$language failed: $actual" }
            Write-Output "$language -> $key OK"
        } finally { $context.Dispose() }
    }
} finally { $thread.CurrentUICulture = $previous }

$area = $type.GetMethod('CloseArea', [Reflection.BindingFlags]'Static,NonPublic')
foreach ($dpi in 96, 120, 144, 192) {
    $rect = $area.Invoke($null, @(0, -200, $dpi))
    $size = [int]($dpi / 3)
    if (!$rect.Contains(-1,-200) -or !$rect.Contains(-$size,-200) -or
        $rect.Contains(-$size-1,-200) -or $rect.Contains(-1,-200+$size)) {
        throw "Incorrect close area at $dpi DPI"
    }
    Write-Output "$dpi DPI OK"
}
