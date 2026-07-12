# PowerShell WinForms Control Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development task-by-task.

**Goal:** 產生可直接啟動的 WinForms 控制面板，安全控制 LDPlayer 的普通戰鬥連點。

**Architecture:** 單一 PowerShell 腳本管理 WinForms 控制項與 `System.Windows.Forms.Timer`；計時器呼叫 ADB，僅在 Live 和普通戰鬥連點皆勾選時執行一次 tap。

**Tech Stack:** Windows PowerShell、System.Windows.Forms、LDPlayer ADB。

## Global Constraints

- 預設所有自動功能及 Live 為關閉。
- 點擊中心為 360,640，間隔 250ms。
- 頭目、英雄、天堂聖擊與舊英雄開關只顯示／記錄，尚不輸入。

### Task 1: WinForms 腳本

**Files:** Create: `tt2-control.ps1`

- [ ] 寫出一段 PowerShell 驗證：新視窗建立後 `$live.Checked -eq $false` 且 `$battle.Checked -eq $false`。
- [ ] 先執行驗證，預期檔案不存在。
- [ ] 實作 WinForms 視窗、狀態列、五個 CheckBox、Live CheckBox、連線／截圖／開始／停止按鈕、日誌 TextBox 與 250ms Timer。
- [ ] Timer 回呼僅在 `$live.Checked -and $battle.Checked -and $running` 時執行 `adb -s emulator-5554 shell input tap 360 640`。
- [ ] 執行 `powershell -ExecutionPolicy Bypass -File .\tt2-control.ps1`，確認視窗開啟且未勾選任何開關。
