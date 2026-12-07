# PreToolUse hook for Edit|Write.
# Blocks hand edits to generated code (CLAUDE.md "Never" rules):
#   - EF Core migrations:      any path containing /Migrations/
#   - Generated API client:    src/web/src/app/core/api/
# Exit 0 = allow, exit 2 = block (stderr is fed back to Claude),
# any other non-zero = non-blocking error (shown, edit still allowed).

$ErrorActionPreference = 'Stop'

try {
    $payload = [Console]::In.ReadToEnd() | ConvertFrom-Json
    $filePath = $payload.tool_input.file_path
}
catch {
    [Console]::Error.WriteLine("protect-generated hook: could not parse hook input: $($_.Exception.Message)")
    exit 1
}

if ([string]::IsNullOrWhiteSpace($filePath)) {
    exit 0
}

$normalized = $filePath -replace '\\', '/'

# -match is case-insensitive in PowerShell, which suits Windows paths.
if ($normalized -match '/Migrations/') {
    [Console]::Error.WriteLine("Blocked: '$filePath' is a generated EF Core migration. Do not edit by hand. Create a new one with: dotnet ef migrations add <Name> -p src/TaskFlow.Infrastructure -s src/TaskFlow.Api (run from src/api).")
    exit 2
}

if ($normalized -match '(^|/)core/api/') {
    [Console]::Error.WriteLine("Blocked: '$filePath' is in the generated API client (core/api/). Do not edit by hand. Regenerate with: cd src/web && npm run gen:api")
    exit 2
}

exit 0
