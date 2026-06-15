$flow = [Console]::In.ReadToEnd() | ConvertFrom-Json
[pscustomobject]@{
  ResponseHeaders = "$($flow.ResponseHeaders)`r`nx-plugin-response: example"
} | ConvertTo-Json -Compress
