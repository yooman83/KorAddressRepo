# Runs all requests in postman_collection_working.json and saves responses to postman_results.json
add-type @"
using System.Net;
using System.Security.Cryptography.X509Certificates;
public class TrustAllCertsPolicy : ICertificatePolicy {
    public bool CheckValidationResult(ServicePoint srvPoint, X509Certificate cert, WebRequest req, int problem) { return true; }
}
"@
[System.Net.ServicePointManager]::CertificatePolicy = New-Object TrustAllCertsPolicy
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$collectionPath = "C:\Work\Address\postman_collection_working.json"
$outputPath     = "C:\Work\Address\postman_results.json"

$collection = Get-Content $collectionPath -Raw -Encoding UTF8 | ConvertFrom-Json
$results = @()

function Invoke-FolderItems($items, [string]$folderPath) {
    foreach ($item in $items) {
        if ($item.item) {
            $nextPath = if ($folderPath) { "$folderPath / $($item.name)" } else { $item.name }
            Invoke-FolderItems $item.item $nextPath
        }
        elseif ($item.request) {
            $url    = $item.request.url.raw
            $method = $item.request.method
            $body   = $item.request.body.raw

            $statusCode = $null
            $responseObj = $null
            $errorText = $null

            try {
                $params = @{
                    Uri         = $url
                    Method      = $method
                    ContentType = "application/json; charset=utf-8"
                    ErrorAction     = "Stop"
                }
                if ($body) {
                    $params.Body = [System.Text.Encoding]::UTF8.GetBytes($body)
                }
                $resp = Invoke-WebRequest @params -UseBasicParsing
                $statusCode = [int]$resp.StatusCode
                $responseObj = $resp.Content | ConvertFrom-Json
            }
            catch {
                if ($_.Exception.Response) {
                    $statusCode = [int]$_.Exception.Response.StatusCode
                    $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
                    $errorText = $reader.ReadToEnd()
                    $reader.Close()
                } else {
                    $errorText = $_.Exception.Message
                }
            }

            $script:results += [PSCustomObject]@{
                Folder     = $folderPath
                Name       = $item.name
                Url        = $url
                StatusCode = $statusCode
                Request    = if ($body) { $body | ConvertFrom-Json } else { $null }
                Response   = $responseObj
                Error      = $errorText
            }
            Write-Host ("[{0}] {1} -> {2}" -f $statusCode, $folderPath, $item.name)
        }
    }
}

Invoke-FolderItems $collection.item ""

$resultsJson = $results | ConvertTo-Json -Depth 10
[System.IO.File]::WriteAllText($outputPath, $resultsJson, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "`nSaved $($results.Count) results to $outputPath"
