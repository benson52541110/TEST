"""Tests for pure NumPy template recognition."""

from __future__ import annotations

import unittest
from unittest.mock import patch

import numpy as np

from tt2_assistant.vision import find_template


class TemplateMatchingTests(unittest.TestCase):
    def test_find_template_returns_center_for_exact_match(self) -> None:
        """An exact template match reports the centre of its screen region."""
        screen = np.zeros((20, 20), dtype=np.uint8)
        template = np.array([[1, 2], [3, 4]], dtype=np.uint8)
        screen[8:10, 12:14] = template

        match = find_template(screen, template, 0.99)

        self.assertIsNotNone(match)
        assert match is not None
        self.assertEqual((13, 9), match.center)

    def test_find_template_rejects_nonfinite_threshold(self) -> None:
        """An invalid confidence requirement cannot authorize a recognition."""
        screen = np.zeros((4, 4), dtype=np.uint8)
        template = np.array([[1, 2], [3, 4]], dtype=np.uint8)
        screen[1:3, 1:3] = template

        self.assertIsNone(find_template(screen, template, float("nan")))

    def test_find_template_returns_none_below_finite_threshold(self) -> None:
        """A finite low-confidence result must not be treated as a match."""
        screen = np.arange(36, dtype=np.uint8).reshape(6, 6)
        template = np.array([[4, 1], [2, 3]], dtype=np.uint8)

        self.assertIsNone(find_template(screen, template, 0.99))

    def test_find_template_rejects_three_channel_inputs(self) -> None:
        """Colour inputs require upstream grayscale conversion."""
        screen = np.zeros((6, 6, 3), dtype=np.uint8)
        template = np.ones((2, 2, 3), dtype=np.uint8)

        self.assertIsNone(find_template(screen, template, 0.5))

    def test_find_template_rejects_constant_template(self) -> None:
        """A zero-variance template cannot provide a reliable match score."""
        screen = np.arange(36, dtype=np.uint8).reshape(6, 6)
        template = np.ones((2, 2), dtype=np.uint8)

        self.assertIsNone(find_template(screen, template, 0.5))

    def test_find_template_rejects_oversized_template(self) -> None:
        """A template that does not fit the screenshot is a safe no-match."""
        screen = np.zeros((3, 3), dtype=np.uint8)
        template = np.ones((4, 4), dtype=np.uint8)

        self.assertIsNone(find_template(screen, template, 0.5))

    def test_find_template_does_not_depend_on_strided_window_materialization(self) -> None:
        """Matching must use bounded memory rather than candidate-window tensors."""
        screen = np.arange(64, dtype=np.uint8).reshape(8, 8)
        template = screen[3:6, 2:5].copy()

        with patch(
            "tt2_assistant.vision.np.lib.stride_tricks.sliding_window_view",
            side_effect=AssertionError("full-screen window materialization"),
        ):
            match = find_template(screen, template, 0.99)

        self.assertIsNotNone(match)


if __name__ == "__main__":
    unittest.main()
