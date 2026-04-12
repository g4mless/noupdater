# NoUpdater
Easy way to disable (and also restore*) windows update within just 3 steps

*Restore function only works when you also disable windows update using this software ;)



https://github.com/user-attachments/assets/da3ad31d-7720-43c5-bc91-4d3271a3db4a

## Whats this software does?
- Disable services that related to windows update (wuauserv, UsoSvc, WaaSMedicSvc, BITS, DoSvc)
- Add some Policies like NoAutoUpdate, WSUS redirection, block WU internet
- Disable Update Orchestrator and WaaS Medic tasks

## Building
```bash
dotnet build -c Release
```

## Running
**Important:** This application requires Administrator privileges to modify Windows Update settings.

```bash
dotnet run
```

Or run the compiled executable from `bin\Release\net48-windows\NoUpdater.exe`

