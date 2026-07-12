"""Tkinter controls for the deliberately opt-in Tap Titans 2 assistant."""

from __future__ import annotations

import argparse
from dataclasses import dataclass
from pathlib import Path
from threading import Thread
import tkinter as tk
from tkinter import ttk
from typing import Callable, Sequence

from tt2_assistant.adb import AdbClient
from tt2_assistant.main import capture_screenshot
from tt2_assistant.runner import BattleRunner


@dataclass
class GuiState:
    """User-selected GUI options; every potentially active option is opt-in."""

    live: bool = False
    battle_tapping: bool = False
    hero_upgrades: bool = False
    boss_challenge: bool = False
    heavenly_strike: bool = False
    older_hero_scan: bool = False


class GuiController:
    """Keep start/stop safety decisions independent from the Tk widgets."""

    def __init__(
        self,
        state: GuiState,
        runner_factory: Callable[..., BattleRunner] = BattleRunner,
        log: Callable[[str], None] | None = None,
    ) -> None:
        self.state = state
        self._runner_factory = runner_factory
        self._log = log or (lambda message: None)
        self._runner: BattleRunner | object | None = None
        self._thread: Thread | None = None
        self.status = "Ready: dry-run mode."

    def start(self, client: object) -> None:
        """Start the runner with the two explicit interaction opt-ins."""
        if self._thread is not None and self._thread.is_alive():
            self.status = "Already running."
            self._log(self.status)
            return

        self._runner = self._runner_factory(
            live=self.state.live, enabled=self.state.battle_tapping
        )
        self._thread = Thread(
            target=self._runner.run, args=(client,), daemon=True, name="tt2-battle-runner"
        )
        self._thread.start()
        if self.state.live and self.state.battle_tapping:
            self.status = "Running: live battle tapping enabled."
        else:
            self.status = "Running: dry-run; battle tapping is disabled."
        self._log(self.status)

    def stop(self) -> None:
        """Request a cooperative runner stop without blocking the GUI."""
        if self._runner is not None:
            request_stop = getattr(self._runner, "request_stop", None)
            if callable(request_stop):
                request_stop()
            else:
                self._runner.stop_event.set()
        self.status = "Stopped."
        self._log(self.status)


class AssistantWindow:
    """A compact, immediately usable window for one explicitly selected device."""

    def __init__(self, root: tk.Tk, serial: str, adb_path: str) -> None:
        self.root = root
        self.serial = serial
        self.adb_path = adb_path
        self.state = GuiState()
        self.status_var = tk.StringVar(value="Ready: dry-run mode.")
        self.option_vars = {
            name: tk.BooleanVar(value=getattr(self.state, name))
            for name in GuiState.__dataclass_fields__
        }
        self.controller = GuiController(self.state, log=self.log)
        self._build()
        self.root.protocol("WM_DELETE_WINDOW", self.close)

    def _build(self) -> None:
        self.root.title("Tap Titans 2 Assistant")
        self.root.minsize(520, 430)
        frame = ttk.Frame(self.root, padding=12)
        frame.grid(sticky="nsew")
        self.root.columnconfigure(0, weight=1)
        self.root.rowconfigure(0, weight=1)
        frame.columnconfigure(0, weight=1)

        ttk.Label(frame, text=f"Device: {self.serial}").grid(row=0, column=0, sticky="w")
        ttk.Label(frame, text=f"ADB: {self.adb_path}").grid(row=1, column=0, sticky="w", pady=(0, 8))

        options = ttk.LabelFrame(frame, text="Opt-in actions", padding=8)
        options.grid(row=2, column=0, sticky="ew")
        labels = {
            "live": "Live mode (permits device actions)",
            "battle_tapping": "Enable battle tapping",
            "hero_upgrades": "Scan hero upgrades",
            "boss_challenge": "Scan boss challenge",
            "heavenly_strike": "Scan Heavenly Strike",
            "older_hero_scan": "Scan older heroes",
        }
        for row, name in enumerate(labels):
            ttk.Checkbutton(
                options,
                text=labels[name],
                variable=self.option_vars[name],
                command=self.sync_state,
            ).grid(row=row, column=0, sticky="w")

        controls = ttk.Frame(frame)
        controls.grid(row=3, column=0, sticky="ew", pady=8)
        for column, (label, command) in enumerate(
            (
                ("Test connection", self.test_connection),
                ("Capture", self.capture),
                ("Start", self.start),
                ("Stop", self.stop),
            )
        ):
            ttk.Button(controls, text=label, command=command).grid(
                row=0, column=column, padx=(0, 6)
            )

        ttk.Label(frame, textvariable=self.status_var).grid(row=4, column=0, sticky="w")
        self.log_text = tk.Text(frame, height=10, width=66, state="disabled", wrap="word")
        self.log_text.grid(row=5, column=0, sticky="nsew", pady=(6, 0))
        frame.rowconfigure(5, weight=1)

    def sync_state(self) -> None:
        """Copy widget values into the testable GUI state model."""
        for name, variable in self.option_vars.items():
            setattr(self.state, name, variable.get())

    def _client(self) -> AdbClient:
        return AdbClient(self.adb_path, self.serial)

    def test_connection(self) -> None:
        """Confirm that ADB can service a harmless screenshot request."""
        try:
            image = self._client().screenshot()
        except RuntimeError as error:
            self.set_status(f"Connection failed: {error}")
            return
        self.set_status(f"Connection succeeded ({len(image)} screenshot bytes).")

    def capture(self) -> None:
        """Store a validated screenshot without sending any input to the device."""
        try:
            destination = capture_screenshot(self._client(), Path("artifacts") / "gui-capture.png")
        except (OSError, RuntimeError, ValueError) as error:
            self.set_status(f"Capture failed: {error}")
            return
        self.set_status(f"Saved screenshot to {destination}.")

    def start(self) -> None:
        """Start the opt-in runner using the current checkbox values."""
        self.sync_state()
        self.controller.start(self._client())
        self.status_var.set(self.controller.status)

    def stop(self) -> None:
        """Stop an active runner immediately at its next cooperative check."""
        self.controller.stop()
        self.status_var.set(self.controller.status)

    def set_status(self, message: str) -> None:
        """Set the status line and append the same message to the activity log."""
        self.status_var.set(message)
        self.log(message)

    def log(self, message: str) -> None:
        """Append a timestamp-free, readable event to the GUI log."""
        self.log_text.configure(state="normal")
        self.log_text.insert("end", f"{message}\n")
        self.log_text.see("end")
        self.log_text.configure(state="disabled")

    def close(self) -> None:
        """Ask the runner to stop before closing the window."""
        self.stop()
        self.root.destroy()


def build_parser() -> argparse.ArgumentParser:
    """Build the GUI command-line parser without constructing any widgets."""
    parser = argparse.ArgumentParser(description="Launch the Tap Titans 2 assistant window.")
    parser.add_argument("--serial", required=True, help="ADB device serial to control")
    parser.add_argument("--adb-path", default="adb", help="Path to the ADB executable")
    return parser


def main(argv: Sequence[str] | None = None) -> int:
    """Launch the GUI for the selected device."""
    args = build_parser().parse_args(argv)
    root = tk.Tk()
    AssistantWindow(root, args.serial, args.adb_path)
    root.mainloop()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
