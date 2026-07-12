"""Small Android Debug Bridge client bound to one explicit serial number."""

from __future__ import annotations

from dataclasses import dataclass
import subprocess


@dataclass(frozen=True)
class AdbClient:
    """Run ADB operations against the configured Android device only."""

    adb_path: str
    serial: str

    def _run(self, *args: str) -> bytes:
        result = subprocess.run(
            [self.adb_path, "-s", self.serial, *args], capture_output=True
        )
        if result.returncode != 0:
            message = result.stderr.decode("utf-8", "replace").strip()
            raise RuntimeError(message)
        return result.stdout

    def screenshot(self) -> bytes:
        """Return a PNG screenshot from the selected device."""
        return self._run("exec-out", "screencap", "-p")

    def tap(self, x: int, y: int) -> None:
        """Tap one screen coordinate on the selected device."""
        self._run("shell", "input", "tap", str(x), str(y))
