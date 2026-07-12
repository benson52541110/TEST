"""Safe command-line entry point for the Tap Titans 2 assistant."""

from __future__ import annotations

import argparse
from pathlib import Path
import tempfile
from typing import Protocol, Sequence

from tt2_assistant.adb import AdbClient


ARTIFACTS_DIRECTORY = Path("artifacts")
PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"


class ScreenshotClient(Protocol):
    """The small portion of an ADB client needed by screenshot capture."""

    def screenshot(self) -> bytes:
        """Return the current device screen as PNG bytes."""


def build_parser() -> argparse.ArgumentParser:
    """Build the side-effect-free command-line parser."""
    parser = argparse.ArgumentParser()
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("capture", "run"):
        command = commands.add_parser(name)
        command.add_argument("--serial", required=True)
        command.add_argument("--adb-path", default="adb")
        if name == "run":
            command.add_argument("--live", action="store_true")
    return parser


def capture_screenshot(client: ScreenshotClient, destination: Path) -> Path:
    """Atomically store a device screenshot after checking its PNG signature."""
    image = client.screenshot()
    if not image.startswith(PNG_SIGNATURE):
        raise ValueError("ADB screenshot did not contain a PNG image")
    if destination.suffix.lower() != ".png":
        raise ValueError("Screenshot artifact must use a .png filename")

    destination.parent.mkdir(parents=True, exist_ok=True)
    temporary_path: Path | None = None
    try:
        with tempfile.NamedTemporaryFile(
            mode="wb", dir=destination.parent, prefix=".capture-", suffix=".tmp", delete=False
        ) as temporary_file:
            temporary_file.write(image)
            temporary_path = Path(temporary_file.name)
        temporary_path.replace(destination)
    except OSError:
        if temporary_path is not None:
            temporary_path.unlink(missing_ok=True)
        raise
    return destination


def execute(args: argparse.Namespace) -> int:
    """Execute an already-parsed command; parsing itself never contacts ADB."""
    if args.command == "capture":
        destination = capture_screenshot(
            AdbClient(args.adb_path, args.serial), ARTIFACTS_DIRECTORY / "capture.png"
        )
        print(f"Saved screenshot to {destination}")
        return 0

    if args.command == "run":
        mode = "live" if args.live else "dry-run"
        print(f"Run mode: {mode}. No actions are configured by this command yet.")
        return 0

    raise ValueError(f"Unsupported command: {args.command}")


def main(argv: Sequence[str] | None = None) -> int:
    """Parse *argv* and execute the selected safe command."""
    return execute(build_parser().parse_args(argv))


if __name__ == "__main__":
    raise SystemExit(main())
