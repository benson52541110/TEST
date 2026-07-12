"""Unit tests for the Android Debug Bridge client."""

from __future__ import annotations

import subprocess
import unittest
from unittest.mock import patch

from tt2_assistant.adb import AdbClient


class AdbClientTests(unittest.TestCase):
    def test_screenshot_uses_selected_serial(self) -> None:
        """Screenshots must be issued only to the explicitly selected device."""
        result = subprocess.CompletedProcess(
            args=[], returncode=0, stdout=b"PNG", stderr=b""
        )

        with patch("tt2_assistant.adb.subprocess.run", return_value=result) as run:
            screenshot = AdbClient("adb", "emulator-5554").screenshot()

        self.assertEqual(b"PNG", screenshot)
        run.assert_called_once_with(
            ["adb", "-s", "emulator-5554", "exec-out", "screencap", "-p"],
            capture_output=True,
        )

    def test_tap_uses_selected_serial_and_coordinate_arguments(self) -> None:
        """Taps must target the selected device and preserve both coordinates."""
        result = subprocess.CompletedProcess(
            args=[], returncode=0, stdout=b"", stderr=b""
        )

        with patch("tt2_assistant.adb.subprocess.run", return_value=result) as run:
            response = AdbClient("adb", "emulator-5554").tap(120, 340)

        self.assertIsNone(response)
        run.assert_called_once_with(
            [
                "adb",
                "-s",
                "emulator-5554",
                "shell",
                "input",
                "tap",
                "120",
                "340",
            ],
            capture_output=True,
        )

    def test_adb_failure_raises_stderr_message(self) -> None:
        """ADB failures surface a readable diagnostic to the caller."""
        result = subprocess.CompletedProcess(
            args=[], returncode=1, stdout=b"", stderr=b"device offline\\n"
        )

        with patch("tt2_assistant.adb.subprocess.run", return_value=result):
            with self.assertRaisesRegex(RuntimeError, "device offline"):
                AdbClient("adb", "emulator-5554").screenshot()


if __name__ == "__main__":
    unittest.main()
