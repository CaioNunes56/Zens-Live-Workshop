# PostToolUse hook: compiles the mod after any .cs edit and feeds compiler errors back to Claude.
# Only C# compiler errors (error CSxxxx) are reported. Other failures (e.g. the .tmod file
# being locked because the game is running) are ignored so they don't derail the agent.

$raw = [Console]::In.ReadToEnd()
try { $data = $raw | ConvertFrom-Json } catch { exit 0 }

$file = $data.tool_input.file_path
if (-not $file -or -not $file.ToLower().EndsWith('.cs')) { exit 0 }

$projectDir = $env:CLAUDE_PROJECT_DIR
if (-not $projectDir) { $projectDir = $data.cwd }
$csproj = Join-Path $projectDir 'ZensLiveWorkshop.csproj'
if (-not (Test-Path $csproj)) { exit 0 }

$output = & dotnet build "$csproj" -nologo -v q -clp:NoSummary 2>&1 | Out-String
$errors = $output -split "`r?`n" | Where-Object { $_ -match 'error CS\d+' } | Select-Object -Unique

if ($errors) {
    [Console]::Error.WriteLine("BUILD FAILED after editing $file.")
    [Console]::Error.WriteLine("Fix these compiler errors before doing anything else. If a type, method or hook does not exist, do NOT guess a replacement: check .claude/skills/tmod-patterns or ask the user.")
    $errors | Select-Object -First 30 | ForEach-Object { [Console]::Error.WriteLine($_.Trim()) }
    exit 2
}
exit 0
