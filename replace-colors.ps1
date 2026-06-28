$replacements = @{
    "#210100"   = "#1C2B48"
    "#FEC790"   = "#E8ECEF"
    "#E6A341"   = "#8EB1D1"
    "#D08272"   = "#A7C7E7"
    "#8C0902"   = "#1C2B48"
    "#F5E6D0"   = "#E8ECEF"

    "#60FEC790" = "#C4D8E5"
    "#40FEC790" = "#408EB1D1"
    "#80FEC790" = "#80C4D8E5"
    "#30FEC790" = "#408EB1D1"
    "#30F5E6D0" = "#55E8ECEF"

    "#0DFFFFFF" = "#1AE8ECEF"
    "#1A8C0902" = "#22A7C7E7"
    "#40D08272" = "#408EB1D1"

    "#1A10B981" = "#228EB1D1"
    "#10B981"   = "#8EB1D1"
}

$extensions = @("*.xaml", "*.cs")

foreach ($ext in $extensions) {
    Get-ChildItem -Path . -Recurse -Filter $ext | ForEach-Object {
        $file = $_.FullName

        if ($file -like "*\bin\*" -or $file -like "*\obj\*") {
            return
        }

        $content = Get-Content $file -Raw

        foreach ($oldColor in $replacements.Keys) {
            $newColor = $replacements[$oldColor]
            $content = $content -replace [regex]::Escape($oldColor), $newColor
        }

        Set-Content -Path $file -Value $content -Encoding UTF8
        Write-Host "Updated: $file"
    }
}

Write-Host ""
Write-Host "Color palette replacement selesai."