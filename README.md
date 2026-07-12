# Tap Titans 2 Assistant

The assistant starts in dry-run mode. No device taps are sent unless both **Live mode** and **Enable battle tapping** are explicitly selected.

## GUI

Launch the Tkinter window for one selected emulator/device:

```powershell
python -m tt2_assistant.gui --serial emulator-5554 --adb-path C:\LDPlayer\LDPlayer14\adb.exe
```

Use **Test connection** for a harmless screenshot request, **Capture** to save `artifacts/gui-capture.png`, **Start** to launch the selected mode, and **Stop** to request a cooperative stop. The activity log records each operation and error.

## Tests

```powershell
$env:PYTHONPATH = 'src'
python -m unittest discover -s tests -v
```
