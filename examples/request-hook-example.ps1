$inputJson = [Console]::In.ReadToEnd()
$flow = $inputJson | ConvertFrom-Json

# Example: add a request header and optionally drop matching traffic.
if ([string]$flow.Url -like "*blocked.example*") {
    [pscustomobject]@{
        Drop = $true
    } | ConvertTo-Json -Compress
    exit
}

[pscustomobject]@{
    Method = $null
    Url = $null
    RequestHeaders = "$($flow.RequestHeaders)`r`nx-mitmstudio-hook: 1"
    RequestBody = $null
} | ConvertTo-Json -Compress
