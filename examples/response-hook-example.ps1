$inputJson = [Console]::In.ReadToEnd()
$flow = $inputJson | ConvertFrom-Json

# Example: add a response header and replace text in JSON/text responses.
$body = [string]$flow.ResponseBody
if ($body -and $body.Contains("example")) {
    $body = $body.Replace("example", "mitmstudio")
}

[pscustomobject]@{
    StatusCode = $null
    StatusText = $null
    ResponseHeaders = "$($flow.ResponseHeaders)`r`nx-mitmstudio-hook: 1"
    ResponseBody = $body
} | ConvertTo-Json -Compress
