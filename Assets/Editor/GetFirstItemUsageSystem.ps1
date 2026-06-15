
$logFile = "C:\Users\Hakit\.gemini\antigravity\brain\3719f808-02f4-4765-bc21-930d09e10b73\.system_generated\logs\transcript_full.jsonl"
$lines = Get-Content $logFile
foreach ($line in $lines) {
    if ($line -match "ItemUsageSystem") {
        $obj = ConvertFrom-Json $line
        if ($obj.tool_calls) {
            foreach ($tc in $obj.tool_calls) {
                if ($tc.args.TargetFile -match "ItemUsageSystem" -and ($tc.name -eq "replace_file_content" -or $tc.name -eq "multi_replace_file_content")) {
                    Write-Host "FOUND EDIT"
                    [System.IO.File]::WriteAllText("C:\Users\Hakit\My project (1)\Assets\Editor\first_item_usage.txt", $line)
                    return
                }
            }
        }
    }
}
