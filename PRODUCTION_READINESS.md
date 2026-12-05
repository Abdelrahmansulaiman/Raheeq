# Raheeq V1.0 Production Readiness

## Verified

- Shared financial calculation engine and delivery rules are covered by 24 passing automated tests.
- Desktop legacy SQLite compatibility migration is implemented.
- Desktop data path: `%LOCALAPPDATA%\Raheeq\Data\raheeq.db`.
- Backup path: `%LOCALAPPDATA%\Raheeq\Backups\`.
- Daily backup is created automatically on application startup and retention is limited to 30 files.
- Desktop Debug executable smoke launch succeeds when WebView2 Runtime is installed.
- Mobile PWA builds and uses persisted local settings while offline.

## Launch

Development desktop: `dotnet run --project src\Raheeq.Desktop\Raheeq.Desktop.csproj`.

Development mobile: `dotnet run --project src\Raheeq.Mobile\Raheeq.Mobile.csproj`.

The self-contained Windows release could not be generated in this environment because NuGet access to `api.nuget.org` was blocked. Run publish on a machine with package restore access:

`dotnet publish src\Raheeq.Desktop\Raheeq.Desktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o release\Raheeq-V1.0`

## Production limitation

Excel XLSX import/export, full restore UI, bidirectional settings synchronization, physical iPhone validation, and live Meta authentication are not verified as production-ready. Do not discard the existing database; back it up before any import or update.
