
$logFile = "C:\Users\Hakit\.gemini\antigravity\brain\3719f808-02f4-4765-bc21-930d09e10b73\.system_generated\logs\transcript_full.jsonl"
$lines = Get-Content $logFile
foreach ($line in $lines) {
    if ($line -match "ItemUsageSystem") {
        Write-Host "Line contains ItemUsageSystem: Length=$($line.Length)"
        try {
            $obj = ConvertFrom-Json $line -ErrorAction Stop
            Write-Host "  Parsed successfully. Step=$($obj.step_index), Source=$($obj.source), Type=$($obj.type)"
        } catch {
            Write-Host "  Failed to parse JSON: $($error[0].Exception.Message)"
        }
    }
}
