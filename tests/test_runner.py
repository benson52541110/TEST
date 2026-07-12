"""Tests for the opt-in battle tapping runner."""

from __future__ import annotations

import unittest

from tt2_assistant.runner import BattleRunner


class RecordingClient:
    """Capture tap requests without communicating with ADB."""

    def __init__(self) -> None:
        self.taps: list[tuple[int, int]] = []

    def tap(self, x: int, y: int) -> None:
        self.taps.append((x, y))


class BattleRunnerStepTests(unittest.TestCase):
    def test_defaults_are_safe_and_do_not_tap(self) -> None:
        """A newly-created runner is dry-run and disabled."""
        runner = BattleRunner()
        client = RecordingClient()

        runner.step(client)

        self.assertFalse(runner.live)
        self.assertFalse(runner.enabled)
        self.assertEqual(0.25, runner.interval_seconds)
        self.assertEqual([], client.taps)

    def test_step_taps_only_when_live_and_enabled(self) -> None:
        """Both explicit safety gates are required for a center-screen tap."""
        disabled_live = RecordingClient()
        dry_run_enabled = RecordingClient()
        live_enabled = RecordingClient()

        BattleRunner(live=True, enabled=False).step(disabled_live)
        BattleRunner(live=False, enabled=True).step(dry_run_enabled)
        BattleRunner(live=True, enabled=True).step(live_enabled)

        self.assertEqual([], disabled_live.taps)
        self.assertEqual([], dry_run_enabled.taps)
        self.assertEqual([(360, 640)], live_enabled.taps)


class BattleRunnerRunTests(unittest.TestCase):
    def test_run_waits_for_the_remaining_interval_then_stops(self) -> None:
        """The interval accounts for work time and a stop prevents another tap."""
        client = RecordingClient()
        times = iter((10.0, 10.1))
        sleeps: list[float] = []

        runner = BattleRunner(
            live=True,
            enabled=True,
            clock=lambda: next(times),
            sleep=lambda seconds: (sleeps.append(seconds), runner.stop_event.set()),
        )

        runner.run(client)

        self.assertEqual([(360, 640)], client.taps)
        self.assertEqual(1, len(sleeps))
        self.assertAlmostEqual(0.15, sleeps[0])

    def test_run_does_not_tap_after_a_stop_request(self) -> None:
        """A pre-existing stop request exits the loop without contacting the client."""
        client = RecordingClient()
        runner = BattleRunner(live=True, enabled=True)
        runner.stop_event.set()

        runner.run(client)

        self.assertEqual([], client.taps)


if __name__ == "__main__":
    unittest.main()
