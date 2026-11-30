param([string]$InputFile, [string]$OutputFile)
Add-Type -AssemblyName System.Drawing
$image = [System.Drawing.Image]::FromFile($InputFile)
try { $image.Save($OutputFile, [System.Drawing.Imaging.ImageFormat]::Png) }
finally { $image.Dispose() }
