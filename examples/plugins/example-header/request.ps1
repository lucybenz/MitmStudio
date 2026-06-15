$flow = [Console]::In.ReadToEnd() | ConvertFrom-Json
[pscustomobject]@{
  RequestHeaders = "$($flow.RequestHeaders)`r`nx-plugin-request: example"
} | ConvertTo-Json -Compress
