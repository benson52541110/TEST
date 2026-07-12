"""Tests for local safety-action rate limiting."""

from __future__ import annotations

from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

from tt2_assistant.engine import RateLimiter
from tt2_assistant.main import PNG_SIGNATURE, build_parser, capture_screenshot


class RateLimiterTests(unittest.TestCase):
    def test_rejects_action_inside_cooldown(self) -> None:
        """Actions closer together than the cooldown are denied."""
        limiter = RateLimiter(cooldown_seconds=2.0, max_actions_per_minute=3)

        self.assertTrue(limiter.allow(0.0))
        self.assertFalse(limiter.allow(1.0))
        self.assertTrue(limiter.allow(2.0))

    def test_rejects_action_after_minute_cap_is_reached(self) -> None:
        """The configured minute cap applies even without a cooldown."""
        limiter = RateLimiter(cooldown_seconds=0.0, max_actions_per_minute=2)

        self.assertTrue(limiter.allow(0.0))
        self.assertTrue(limiter.allow(1.0))
        self.assertFalse(limiter.allow(2.0))

    def test_allows_action_when_old_history_expires(self) -> None:
        """Actions at least sixty seconds old no longer consume the cap."""
        limiter = RateLimiter(cooldown_seconds=0.0, max_actions_per_minute=1)

        self.assertTrue(limiter.allow(0.0))
        self.assertFalse(limiter.allow(59.9))
        self.assertTrue(limiter.allow(60.0))


class CommandLineTests(unittest.TestCase):
    def test_run_defaults_to_dry_run(self) -> None:
        """The run command requires an explicit --live opt-in."""
        args = build_parser().parse_args(["run", "--serial", "emulator-5554"])

        self.assertFalse(args.live)

    def test_capture_writes_a_png_artifact(self) -> None:
        """Capture stores only a valid PNG payload at the requested path."""
        class ScreenshotClient:
            def screenshot(self) -> bytes:
                return PNG_SIGNATURE + b"screen-data"

        with TemporaryDirectory() as directory:
            destination = Path(directory) / "nested" / "capture.png"

            written_path = capture_screenshot(ScreenshotClient(), destination)

            self.assertEqual(destination, written_path)
            self.assertEqual(PNG_SIGNATURE + b"screen-data", destination.read_bytes())

    def test_capture_rejects_a_non_png_payload_without_creating_an_artifact(self) -> None:
        """Unexpected ADB output is never persisted as an image artifact."""
        class ScreenshotClient:
            def screenshot(self) -> bytes:
                return b"not a png"

        with TemporaryDirectory() as directory:
            destination = Path(directory) / "capture.png"

            with self.assertRaisesRegex(ValueError, "PNG"):
                capture_screenshot(ScreenshotClient(), destination)

            self.assertFalse(destination.exists())


if __name__ == "__main__":
    unittest.main()
