# Tap Titans 2 GUI and Tapping Implementation Plan

> **For agentic workers:** Use superpowers:subagent-driven-development task-by-task.

**Goal:** 提供 Tkinter GUI，能明確開關普通戰鬥連點與現有功能，並以 dry-run 為預設。

**Architecture:** `runner.py` 管理可停止的低頻點擊迴圈；`gui.py` 僅管理控制項、狀態與日誌，透過 runner 啟停。ADB 輸入只有在 GUI 的 Live 開關與戰鬥連點同時啟用時才可送出。

**Tech Stack:** Python 3.12、Tkinter、標準函式庫 unittest、LDPlayer ADB。

## Global Constraints

- 預設 dry-run、普通戰鬥連點關閉。
- Live 與戰鬥連點兩者皆啟用才傳送 tap。
- 點擊間隔至少 0.25 秒；停止必須在一次間隔內生效。
- GUI 顯示 ADB 裝置、模式、功能開關與最後動作。

### Task 1: 安全戰鬥連點 Runner

**Files:** Create: `src/tt2_assistant/runner.py`; Create: `tests/test_runner.py`

- [ ] 寫失敗測試：`BattleRunner(live=False).step(client)` 不呼叫 `tap`；`live=True, enabled=True` 只以 `(360, 640)` 呼叫一次。
- [ ] 執行 bundled Python 的 `unittest tests.test_runner -v`，預期缺少模組失敗。
- [ ] 實作含 `enabled`、`live`、`interval_seconds=0.25` 與 `stop_event` 的 `BattleRunner`；依賴注入 clock 與 sleep 以便測試。
- [ ] 重跑 focused 與完整 unittest，預期全綠。

### Task 2: Tkinter 控制面板

**Files:** Create: `src/tt2_assistant/gui.py`; Create: `tests/test_gui.py`; Modify: `README.md`

- [ ] 寫失敗測試：`GuiState()` 預設 `live=False`、`battle_tapping=False`，並含 `hero_upgrades`、`boss_challenge`、`heavenly_strike`、`older_hero_scan` 欄位。
- [ ] 執行 focused unittest，預期缺少模組失敗。
- [ ] 實作 `GuiState` 與 Tkinter 視窗：狀態列、五個開關、Live 勾選、測試連線／擷取畫面／開始／停止按鈕、唯讀日誌。
- [ ] 文件化 `python -m tt2_assistant.gui --serial emulator-5554 --adb-path <path>`；重跑完整 unittest。

## Self-Review

- Task 1 保證 Live 以外絕不點擊且可停止。
- Task 2 列出使用者要求的全部功能與操作按鈕。
