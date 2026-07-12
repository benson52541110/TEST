"""Safety controls for local game-assistant actions."""

from __future__ import annotations

from dataclasses import dataclass, field


@dataclass
class RateLimiter:
    """Permit actions only within configured cooldown and one-minute limits."""

    cooldown_seconds: float
    max_actions_per_minute: int
    history: list[float] = field(default_factory=list)

    def allow(self, now: float) -> bool:
        """Record and allow an action at *now* when safety limits permit it."""
        self.history = [item for item in self.history if now - item < 60]
        if self.history and now - self.history[-1] < self.cooldown_seconds:
            return False
        if len(self.history) >= self.max_actions_per_minute:
            return False

        self.history.append(now)
        return True
