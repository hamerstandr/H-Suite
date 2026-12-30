$ErrorActionPreference='Stop'
dotnet run --project HSuite/Tests -c Release
if ($LASTEXITCODE) { exit 1 }
dotnet run --project HSuite/CalendarTests -c Release
if ($LASTEXITCODE) { exit 1 }
