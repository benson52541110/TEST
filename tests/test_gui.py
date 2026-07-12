"""Focused tests for the opt-in Tkinter GUI model and controller."""

from __future__ import annotations

import unittest

from tt2_assistant.gui import GuiController, GuiState, build_parser


class RecordingRunner:
    """Small runner substitute that records GUI start and stop requests."""

    def __init__(self, *, live: bool, enabled: bool) -> None:
        self.live = live
        self.enabled = enabled
        self.started = False
        self.stopped = False

    def run(self, client: object) -> None:
        self.started = True

    def request_stop(self) -> None:
        self.stopped = True


class GuiStateTests(unittest.TestCase):
    def test_defaults_are_safe_and_expose_each_optional_action(self) -> None:
        """A new GUI session never opts in to live interaction or actions."""
        state = GuiState()

        self.assertFalse(state.live)
        self.assertFalse(state.battle_tapping)
        self.assertFalse(state.hero_upgrades)
        self.assertFalse(state.boss_challenge)
        self.assertFalse(state.heavenly_strike)
        self.assertFalse(state.older_hero_scan)


class GuiControllerTests(unittest.TestCase):
    def test_start_passes_both_explicit_tapping_opt_ins_to_runner(self) -> None:
        """Starting carries the two independent safety gates into the runner."""
        created: list[RecordingRunner] = []

        def make_runner(*, live: bool, enabled: bool) -> RecordingRunner:
            runner = RecordingRunner(live=live, enabled=enabled)
            created.append(runner)
            return runner

        controller = GuiController(
            GuiState(live=True, battle_tapping=True), runner_factory=make_runner
        )

        controller.start(client=object())

        self.assertEqual(1, len(created))
        self.assertTrue(created[0].live)
        self.assertTrue(created[0].enabled)
        self.assertEqual("Running: live battle tapping enabled.", controller.status)

    def test_stop_requests_cooperative_stop_on_active_runner(self) -> None:
        """Stop signals the runner and returns the controller to an idle status."""
        created: list[RecordingRunner] = []

        def make_runner(*, live: bool, enabled: bool) -> RecordingRunner:
            runner = RecordingRunner(live=live, enabled=enabled)
            created.append(runner)
            return runner

        controller = GuiController(GuiState(), runner_factory=make_runner)
        controller.start(client=object())
        controller.stop()

        self.assertTrue(created[0].stopped)
        self.assertEqual("Stopped.", controller.status)


class GuiParserTests(unittest.TestCase):
    def test_parser_accepts_explicit_adb_connection_settings(self) -> None:
        """The module entry point can be launched against one chosen device."""
        args = build_parser().parse_args(
            ["--serial", "emulator-5554", "--adb-path", r"C:\\LDPlayer\\LDPlayer14\\adb.exe"]
        )

        self.assertEqual("emulator-5554", args.serial)
        self.assertEqual(r"C:\\LDPlayer\\LDPlayer14\\adb.exe", args.adb_path)


if __name__ == "__main__":
    unittest.main()
