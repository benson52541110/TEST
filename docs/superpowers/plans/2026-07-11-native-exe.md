# Native EXE Implementation Plan

> **For agentic workers:** Use superpowers:subagent-driven-development task-by-task.

**Goal:** 以系統 C# 編譯器產生可雙擊的 TT2Control.exe。

**Architecture:** 單一 C# WinForms 檔案直接呼叫 LDPlayer ADB；計時器只在 Live 與普通戰鬥連點皆啟用時輸入。

**Tech Stack:** .NET Framework WinForms、csc.exe、LDPlayer ADB。

## Global Constraints

- 所有功能及 Live 預設未勾選。
- 只有 Live、普通戰鬥連點、開始中三條件成立時每 250ms 點擊 (360,640)。
- 其餘功能開關只呈現於 UI，不輸入。

### Task 1: 編譯原生控制面板

**Files:** Create: `native/TT2Control.cs`; Create: `outputs/TT2Control.exe`

- [ ] 寫編譯前檢查：輸出檔不存在。
- [ ] 實作 C# WinForms，加入狀態、功能 CheckBox、Live、開始／停止／連線／截圖／日誌與安全 Timer。
- [ ] 用 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:outputs\TT2Control.exe native\TT2Control.cs` 編譯。
- [ ] 啟動 EXE，確認視窗出現且 Live、普通戰鬥連點均未勾選。
