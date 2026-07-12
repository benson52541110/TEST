# Tap Titans 2 頭目循環 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans task-by-task.

**Goal:** 加入頭目挑戰、天堂聖擊、60 秒恢復與舊英雄巡覽的安全決策狀態機。

**Architecture:** 在 `engine.py` 新增純函式狀態機；視覺層只回傳模板命中，ADB 層只執行已核准的單一動作。執行器以 dry-run 為預設。

**Tech Stack:** Python 3.12、NumPy、標準函式庫 unittest、LDPlayer ADB。

## Global Constraints

- 頭目與技能只在可信模板命中時觸發。
- 失敗後恢復普通戰鬥與英雄升級 60 秒。
- 最多連續失敗 3 次；未知畫面或 ADB 失敗即停止。
- 每次恢復期巡覽最多兩頁較早英雄，完成後回到最新英雄。
- 不使用 OCR，不處理廣告、Prestige、其他技能或付費。

### Task 1: 頭目狀態機

**Files:** Modify: `src/tt2_assistant/engine.py`; Modify: `tests/test_engine.py`

- [ ] 寫失敗測試：`BossCycle(60, 3).next("normal", boss=True, now=0)` 回傳 `Action("challenge_boss")`，失敗後在 `now=1` 回傳 `Action("recover")`，在 `now=61` 才再次允許挑戰。
- [ ] 執行：`<bundled-python> -m unittest tests.test_engine -v`；預期因 `BossCycle` 缺失失敗。
- [ ] 實作 `BossCycle`，狀態限於 `normal`、`boss`、`recover`、`stopped`；第三次 `boss_failed` 轉為 `stopped`。
- [ ] 重跑 focused 與 `unittest discover -s tests -v`，預期全綠。

### Task 2: 天堂聖擊與英雄巡覽決策

**Files:** Modify: `src/tt2_assistant/engine.py`; Modify: `tests/test_engine.py`

- [ ] 寫失敗測試：僅 `boss` 狀態且 cooldown 已過時產生 `Action("heavenly_strike")`；`recover` 狀態依序回傳 `scan_older_heroes` 兩次、`return_latest_heroes` 一次。
- [ ] 執行 focused unittest，預期缺少決策函式。
- [ ] 實作 `next_boss_action(state, heavenly_ready, now)` 與 `HeroScan(max_pages=2)`；不可在 recover 外施放技能。
- [ ] 重跑 focused 與完整 unittest，預期全綠。

### Task 3: 模板接線與 dry-run 執行器

**Files:** Modify: `src/tt2_assistant/main.py`; Create: `tests/test_main.py`; Modify: `README.md`

- [ ] 寫失敗測試：未加 `--live` 時 `dispatch(Action("challenge_boss"))` 只記錄、不呼叫 `AdbClient.tap`。
- [ ] 執行 focused unittest，預期缺少 dispatcher。
- [ ] 實作模板名稱到動作的映射：`boss.png`、`heavenly_strike.png`、`boss_failed.png`；所有點擊都先通過 `RateLimiter`。
- [ ] 文件化模板擷取、60 秒恢復、兩頁舊英雄巡覽與 `--live` 警告；重跑完整 unittest。

## Self-Review

- Task 1 覆蓋頭目挑戰、60 秒與三次停止。
- Task 2 覆蓋天堂聖擊與舊英雄兩頁巡覽。
- Task 3 覆蓋 dry-run、ADB 接線與校準文件。
