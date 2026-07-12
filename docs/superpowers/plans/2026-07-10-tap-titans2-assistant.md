# Tap Titans 2 畫面導向助手 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (\`- [ ]\`) syntax for tracking.

**Goal:** 建立經由 LDPlayer ADB 截圖、預設只分析並記錄，明確啟用後才受限點擊的 Python 工具。

**Architecture:** adb.py 負責裝置 I/O；vision.py 負責模板座標；engine.py 負責動作決策和節流；main.py 組裝 CLI 與 dry-run/live 模式。

**Tech Stack:** Python 3.11+、OpenCV、NumPy、pytest、LDPlayer ADB。

## Global Constraints

- 初始校準為 LDPlayer 1280×720、DPI 240。
- 預設 dry-run；只有 --live 可傳送 ADB 點擊。
- 不讀取帳密、不處理廣告、Prestige、技能或付費。
- 未知畫面、低可信度、ADB 失敗或超過上限時停止並保存最後截圖。
- ADB 序號必須由 CLI 指定。

## Environment Adaptation

本工作區可用的內建 Python 是 3.12，已含 NumPy 與 Pillow，但不含 pytest 與 OpenCV。為了維持零額外安裝且可執行測試，本計畫中的 pytest 改用標準函式庫 `unittest`，所有測試以 `python -m unittest discover -v` 執行；模板比對以 NumPy 實作歸一化相關係數，不依賴 OpenCV。此調整不改變介面、dry-run 預設或安全限制。

---

## File Structure

- pyproject.toml：相依與 pytest 設定。
- src/tt2_assistant/adb.py：ADB 截圖與單次點擊。
- src/tt2_assistant/vision.py：模板比對。
- src/tt2_assistant/engine.py：動作決策與節流。
- src/tt2_assistant/main.py：capture、run 子命令。
- tests/：不需實機的單元測試。
- assets/templates/：使用者裁切的 UI 模板。
- artifacts/：本機除錯截圖（PNG 不提交）。

### Task 1: 建立 ADB 客戶端

**Files:**
- Create: pyproject.toml
- Create: src/tt2_assistant/__init__.py
- Create: src/tt2_assistant/adb.py
- Create: tests/test_adb.py

**Interfaces:**
- Produces: AdbClient(adb_path: str, serial: str)、screenshot() -> bytes、tap(x: int, y: int) -> None。

- [ ] **Step 1: 寫失敗測試**

~~~python
from tt2_assistant.adb import AdbClient

def test_screenshot_uses_selected_serial(monkeypatch):
    calls = []
    result = type("R", (), {"returncode": 0, "stdout": b"PNG", "stderr": b""})()
    monkeypatch.setattr("subprocess.run", lambda args, **kwargs: calls.append(args) or result)
    assert AdbClient("adb", "emulator-5554").screenshot() == b"PNG"
    assert calls == [["adb", "-s", "emulator-5554", "exec-out", "screencap", "-p"]]
~~~

- [ ] **Step 2: 驗證紅燈**

Run: python -m pytest tests/test_adb.py::test_screenshot_uses_selected_serial -v

Expected: ModuleNotFoundError，因為實作尚不存在。

- [ ] **Step 3: 寫最小實作**

~~~toml
[project]
name = "tt2-assistant"
version = "0.1.0"
requires-python = ">=3.11"
dependencies = ["numpy>=2.0", "opencv-python>=4.10"]

[tool.pytest.ini_options]
pythonpath = ["src"]
testpaths = ["tests"]
~~~

~~~python
from dataclasses import dataclass
import subprocess

@dataclass(frozen=True)
class AdbClient:
    adb_path: str
    serial: str

    def _run(self, *args: str) -> bytes:
        result = subprocess.run([self.adb_path, "-s", self.serial, *args], capture_output=True)
        if result.returncode != 0:
            raise RuntimeError(result.stderr.decode("utf-8", "replace").strip())
        return result.stdout

    def screenshot(self) -> bytes:
        return self._run("exec-out", "screencap", "-p")

    def tap(self, x: int, y: int) -> None:
        self._run("shell", "input", "tap", str(x), str(y))
~~~

- [ ] **Step 4: 驗證綠燈**

Run: python -m pytest tests/test_adb.py -v

Expected: 1 passed。

- [ ] **Step 5: 提交**

~~~bash
git add pyproject.toml src/tt2_assistant tests/test_adb.py
git commit -m "feat: add ADB client"
~~~

### Task 2: 新增模板辨識

**Files:**
- Create: src/tt2_assistant/vision.py
- Create: tests/test_vision.py
- Create: assets/templates/.gitkeep

**Interfaces:**
- Produces: Match(center: tuple[int, int], score: float)、find_template(screen, template, threshold) -> Match | None。

- [ ] **Step 1: 寫失敗測試**

~~~python
import numpy as np
from tt2_assistant.vision import find_template

def test_find_template_returns_center_for_exact_match():
    screen = np.zeros((20, 20), dtype=np.uint8)
    template = np.array([[1, 2], [3, 4]], dtype=np.uint8)
    screen[8:10, 12:14] = template
    assert find_template(screen, template, 0.99).center == (13, 9)
~~~

- [ ] **Step 2: 驗證紅燈**

Run: python -m pytest tests/test_vision.py::test_find_template_returns_center_for_exact_match -v

Expected: ModuleNotFoundError。

- [ ] **Step 3: 寫最小實作**

~~~python
from dataclasses import dataclass
import cv2
import numpy as np

@dataclass(frozen=True)
class Match:
    center: tuple[int, int]
    score: float

def find_template(screen: np.ndarray, template: np.ndarray, threshold: float) -> Match | None:
    score, _, _, top_left = cv2.minMaxLoc(cv2.matchTemplate(screen, template, cv2.TM_CCOEFF_NORMED))
    if score < threshold:
        return None
    height, width = template.shape[:2]
    return Match((top_left[0] + width // 2, top_left[1] + height // 2), float(score))
~~~

- [ ] **Step 4: 驗證綠燈**

Run: python -m pytest tests/test_vision.py -v

Expected: 1 passed。

- [ ] **Step 5: 提交**

~~~bash
git add src/tt2_assistant/vision.py tests/test_vision.py assets/templates/.gitkeep
git commit -m "feat: add template matching"
~~~

### Task 3: 實作安全節流

**Files:**
- Create: src/tt2_assistant/engine.py
- Create: tests/test_engine.py

**Interfaces:**
- Produces: RateLimiter(cooldown_seconds, max_actions_per_minute)、allow(now) -> bool。

- [ ] **Step 1: 寫失敗測試**

~~~python
from tt2_assistant.engine import RateLimiter

def test_rate_limiter_rejects_action_inside_cooldown():
    limiter = RateLimiter(cooldown_seconds=2.0, max_actions_per_minute=3)
    assert limiter.allow(0.0)
    assert not limiter.allow(1.0)
    assert limiter.allow(2.0)
~~~

- [ ] **Step 2: 驗證紅燈**

Run: python -m pytest tests/test_engine.py::test_rate_limiter_rejects_action_inside_cooldown -v

Expected: ModuleNotFoundError。

- [ ] **Step 3: 寫最小實作**

~~~python
from dataclasses import dataclass, field

@dataclass
class RateLimiter:
    cooldown_seconds: float
    max_actions_per_minute: int
    history: list[float] = field(default_factory=list)

    def allow(self, now: float) -> bool:
        self.history = [item for item in self.history if now - item < 60]
        if self.history and now - self.history[-1] < self.cooldown_seconds:
            return False
        if len(self.history) >= self.max_actions_per_minute:
            return False
        self.history.append(now)
        return True
~~~

- [ ] **Step 4: 驗證綠燈**

Run: python -m pytest tests/test_engine.py -v

Expected: 1 passed。

- [ ] **Step 5: 提交**

~~~bash
git add src/tt2_assistant/engine.py tests/test_engine.py
git commit -m "feat: add action rate limiter"
~~~

### Task 4: 組裝預設安全的 CLI

**Files:**
- Create: src/tt2_assistant/main.py
- Create: .gitignore
- Create: artifacts/.gitkeep
- Modify: tests/test_engine.py

**Interfaces:**
- Produces: python -m tt2_assistant.main capture --serial SERIAL 與 python -m tt2_assistant.main run --serial SERIAL [--live]。

- [ ] **Step 1: 寫失敗測試**

~~~python
from tt2_assistant.main import build_parser

def test_run_defaults_to_dry_run():
    args = build_parser().parse_args(["run", "--serial", "emulator-5554"])
    assert args.live is False
~~~

- [ ] **Step 2: 驗證紅燈**

Run: python -m pytest tests/test_engine.py::test_run_defaults_to_dry_run -v

Expected: ModuleNotFoundError。

- [ ] **Step 3: 寫最小實作**

~~~python
import argparse

def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser()
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("capture", "run"):
        command = commands.add_parser(name)
        command.add_argument("--serial", required=True)
        command.add_argument("--adb-path", default="adb")
        if name == "run":
            command.add_argument("--live", action="store_true")
    return parser
~~~

~~~gitignore
.venv/
__pycache__/
.pytest_cache/
artifacts/*.png
assets/templates/*.png
~~~

- [ ] **Step 4: 驗證綠燈**

Run: python -m pytest -v

Expected: all tests pass。

- [ ] **Step 5: 提交**

~~~bash
git add src/tt2_assistant/main.py tests/test_engine.py .gitignore artifacts/.gitkeep
git commit -m "feat: add safe command line interface"
~~~

### Task 5: 校準與實機驗收

**Files:**
- Create: README.md

**Interfaces:**
- Consumes: 使用者指定的 ADB 序號、1280×720 遊戲截圖與自行裁切的英雄／升級模板。

- [ ] **Step 1: 文件化校準流程**

~~~markdown
1. 執行 adb devices，記錄 LDPlayer 序號。
2. 執行 python -m tt2_assistant.main capture --serial <SERIAL>。
3. 裁切英雄入口與升級按鈕，存成 assets/templates/hero.png 與 assets/templates/upgrade.png。
4. 先執行不帶 --live 的 run，確認日誌沒有 ADB tap。
5. 結果正確才以 --live 觀察短時間操作。
~~~

- [ ] **Step 2: 執行所有測試**

Run: python -m pytest -v

Expected: all tests pass。

- [ ] **Step 3: 執行實機擷取驗收**

Run: adb -s <SERIAL> get-state；接著執行 capture 子命令。

Expected: 前者為 device，後者在 artifacts/ 產生 PNG，且不送出 tap。

- [ ] **Step 4: 提交**

~~~bash
git add README.md
git commit -m "docs: add calibration instructions"
~~~

## Self-Review

- Spec coverage: Task 1 是 ADB 與選定裝置；Task 2 是模板可信座標；Task 3 是節流；Task 4 是預設 dry-run；Task 5 是校準與實機驗收。
- Placeholder scan: 沒有未完成標記或未定義的函式。
- Type consistency: AdbClient、Match、RateLimiter 的名稱與簽名在任務間一致。
