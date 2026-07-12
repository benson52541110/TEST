# Hero Upgrade Wiring Implementation Plan

> **For agentic workers:** Use subagent-driven development.

**Goal:** 讓 EXE 的英雄升級開關在 Live 模式下實際識別並點擊可購買升級。

**Architecture:** EXE 透過 ADB 擷取 PNG 到暫存檔，用 `Bitmap` 在右側英雄按鈕區尋找橙色矩形；每個 1 秒週期最多點擊一個最高可見的按鈕，再重新截圖。

**Tech Stack:** C# WinForms、System.Drawing、LDPlayer ADB。

## Constraints

- 僅在 Live、英雄升級、開始三者同時開啟時執行。
- 先點英雄分頁 (180,1250)，再在右側 x=500..710、y=880..1220 找橙色升級按鈕。
- 每秒最多一個升級點擊；偵測失敗只寫日誌。
- 不處理付費、廣告或未知彈窗。

### Task 1: C# 影像判斷與操作

**Files:** Modify: `native/TT2Control.cs`; Modify: `outputs/TT2Control.exe`

- [ ] 寫失敗測試／診斷：英雄升級未接線時勾選開關只產生日誌。
- [ ] 實作 ADB screencap、Bitmap 橙色區域掃描、最高可見按鈕中心計算與每秒節流。
- [ ] 將 Timer 接到英雄升級開關；在符合條件時先開英雄分頁、再點檢出的按鈕。
- [ ] 編譯、覆蓋桌面 EXE，並先以 Live 關閉狀態啟動驗證沒有輸入。
