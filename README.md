# NoUpdater (WinForms Edition)
Easy way to disable (and also restore*) windows update within just 3 steps

*Restore function only works when you also disable windows update using this software ;)

![demo](assets/demo.gif)

This is the WinForms/.NET version of NoUpdater, rewritten from the original Rust implementation.

## What my software does?
- Disable services that related to windows update (wuauserv, UsoSvc, WaaSMedicSvc, BITS, DoSvc)
- Add some Policies like NoAutoUpdate, WSUS redirection, block WU internet
- Lastly, Disable Update Orchestrator and WaaS Medic tasks

## Building
```bash
dotnet build -c Release
```

## Running
**Important:** This application requires Administrator privileges to modify Windows Update settings.

```bash
dotnet run
```

Or run the compiled executable from `bin\Release\net10.0-windows\NoUpdater.exe`

