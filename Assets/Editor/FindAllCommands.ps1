
$logFile = "C:\Users\Hakit\.gemini\antigravity\brain\3719f808-02f4-4765-bc21-930d09e10b73\.system_generated\logs\transcript_full.jsonl"
$lines = Get-Content $logFile
foreach ($line in $lines) {
    if ($line -match "run_command") {
        $obj = ConvertFrom-Json $line
        if ($obj.tool_calls) {
            foreach ($tc in $obj.tool_calls) {
                if ($tc.name -eq "run_command" -and $tc.args.CommandLine -match "Unity") {
                    Write-Host "FOUND UNITY COMMAND:"
                    Write-Host $tc.args.CommandLine
                    Write-Host ""
                }
            }
        }
    }
}
Write-Host "Done scanning command history"
