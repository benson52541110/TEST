"""Opt-in battle tapping loop with cooperative stopping."""

from __future__ import annotations

from dataclasses import dataclass, field
from threading import Event
import time
from typing import Callable, Protocol


class TapClient(Protocol):
    """The small client surface required by :class:`BattleRunner`."""

    def tap(self, x: int, y: int) -> None:
        """Tap the device at the supplied screen coordinate."""


@dataclass
class BattleRunner:
    """Tap the battle-screen centre only after two explicit opt-ins."""

    live: bool = False
    enabled: bool = False
    interval_seconds: float = 0.25
    stop_event: Event = field(default_factory=Event)
    clock: Callable[[], float] = time.monotonic
    sleep: Callable[[float], None] = time.sleep

    def step(self, client: TapClient) -> bool:
        """Perform one centre tap when live mode and tapping are both enabled."""
        if not (self.live and self.enabled):
            return False

        client.tap(360, 640)
        return True

    def run(self, client: TapClient) -> None:
        """Repeat guarded steps at the configured interval until stopped."""
        while not self.stop_event.is_set():
            started_at = self.clock()
            self.step(client)
            remaining = self.interval_seconds - (self.clock() - started_at)
            if remaining > 0 and not self.stop_event.is_set():
                self.sleep(remaining)
