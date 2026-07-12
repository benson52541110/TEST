# PowerShell WinForms 控制面板設計

## 目標

提供不依賴 Tcl/Tk 的 Windows 原生控制面板，操作 LDPlayer ADB 並顯示現有助手功能。

## 介面

- 狀態列：ADB 裝置、Live／Dry-run、最後動作。
- 開關：普通戰鬥連點、英雄升級、舊英雄巡覽、頭目挑戰、天堂聖擊。
- 按鈕：測試連線、擷取畫面、開始、停止。
- 日誌：顯示使用者動作、ADB 結果與點擊狀態。

## 安全規則

- 所有開關預設關閉，Live 預設關閉。
- 只有 Live 與普通戰鬥連點同時勾選時可送出 ADB tap。
- 點擊間隔至少 250ms，停止後取消下一輪計時器。
- 頭目、英雄與技能開關僅顯示／記錄，直到其 Python 決策功能完成接線。

## 執行方式

以 Windows PowerShell 執行同一個 `.ps1` 檔案，使用 `C:\LDPlayer\LDPlayer14\adb.exe` 和 `emulator-5554` 作為預設，但允許在程式頂端修改。
