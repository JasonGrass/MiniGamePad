$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$source = [Drawing.Image]::FromFile((Resolve-Path "$PSScriptRoot/../assets/gamepad.png"))
$target = (Resolve-Path "$PSScriptRoot/../src/GamePad.App/Assets").Path

try {
    $sizes = @(16,24,32,48,64,128,256)
    $stream = [IO.BinaryWriter]::new([IO.File]::Create("$target/GamePad.ico"))
    $payload = [IO.MemoryStream]::new()
    try {
        $stream.Write([uint16]0)
        $stream.Write([uint16]1)
        $stream.Write([uint16]$sizes.Count)
        foreach ($size in $sizes) {
            $bmp = [Drawing.Bitmap]::new($source,$size,$size)
            $offset = $payload.Position
            $png = [IO.MemoryStream]::new()
            $bmp.Save($png,[Drawing.Imaging.ImageFormat]::Png)
            $bmp.Dispose()
            $stream.Write([byte]($size % 256))
            $stream.Write([byte]($size % 256))
            $stream.Write([uint16]0)
            $stream.Write([uint16]1)
            $stream.Write([uint16]32)
            $stream.Write([uint32]$png.Length)
            $stream.Write([uint32](6 + 16 * $sizes.Count + $offset))
            $png.WriteTo($payload)
            $png.Dispose()
        }
        $stream.Write($payload.ToArray())
    } finally {
        $payload.Dispose()
        $stream.Dispose()
    }
} finally { $source.Dispose() }
