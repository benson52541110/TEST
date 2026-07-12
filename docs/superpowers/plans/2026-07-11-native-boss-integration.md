# Native Boss Integration Plan

> **For agentic workers:** Use subagent-driven development.

**Goal:** 在中文版 TT2Control.exe 整合頭目挑戰、天堂聖擊與 60 秒恢復流程。

**Architecture:** 共用 ADB 截圖與色彩／模板區域判斷；所有動作由既有 Timer 節流，英雄升級、頭目與技能各自獨立開關。

**Tech Stack:** C# WinForms、System.Drawing、LDPlayer ADB。

## Constraints

- Live、開始與對應功能開關同時開啟才動作。
- 頭目挑戰只在右上角按鈕區被辨識時點擊一次。
- 頭目戰中天堂聖擊最多每 10 秒一次。
- 失敗後 60 秒內不再挑戰，期間允許英雄升級與普通戰鬥。
- 三次連續失敗後停止頭目挑戰並寫日誌。

### Task 1: 原生頭目與技能流程

**Files:** Modify: `native/TT2Control.cs`; Modify: `outputs/TT2Control.exe`

- [ ] 寫診斷／測試，驗證預設開關不呼叫頭目或技能 ADB。
- [ ] 實作狀態、截圖辨識、頭目點擊、技能點擊、失敗冷卻與三次停止。
- [ ] 保持英雄升級與普通戰鬥連點互不影響。
- [ ] 編譯、覆蓋桌面 EXE，啟動並確認預設安全狀態。
