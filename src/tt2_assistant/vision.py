"""Pure screen/template matching utilities with no device-side effects."""

from __future__ import annotations

from dataclasses import dataclass

import numpy as np


@dataclass(frozen=True)
class Match:
    """The centre coordinate and normalized confidence of a template match."""

    center: tuple[int, int]
    score: float


def find_template(
    screen: np.ndarray, template: np.ndarray, threshold: float
) -> Match | None:
    """Return the strongest normalized match when it reaches ``threshold``."""
    if not np.isfinite(threshold):
        return None
    if screen.ndim != 2 or template.ndim != 2:
        return None

    template_height, template_width = template.shape
    screen_height, screen_width = screen.shape
    if (
        template_height == 0
        or template_width == 0
        or template_height > screen_height
        or template_width > screen_width
    ):
        return None

    screen_values = screen.astype(np.float64, copy=False)
    template_values = template.astype(np.float64, copy=False)
    centered_template = template_values - template_values.mean()
    template_variance = float(np.sum(centered_template * centered_template))
    if template_variance <= 0:
        return None

    full_shape = (screen_height + template_height - 1, screen_width + template_width - 1)
    convolution = np.fft.irfftn(
        np.fft.rfftn(screen_values, full_shape, axes=(0, 1))
        * np.fft.rfftn(centered_template[::-1, ::-1], full_shape, axes=(0, 1)),
        full_shape,
        axes=(0, 1),
    )
    numerator = convolution[
        template_height - 1 : screen_height,
        template_width - 1 : screen_width,
    ]

    integral = np.pad(screen_values.cumsum(axis=0).cumsum(axis=1), ((1, 0), (1, 0)))
    squared_integral = np.pad(
        (screen_values * screen_values).cumsum(axis=0).cumsum(axis=1),
        ((1, 0), (1, 0)),
    )
    sums = (
        integral[template_height:, template_width:]
        - integral[:-template_height, template_width:]
        - integral[template_height:, :-template_width]
        + integral[:-template_height, :-template_width]
    )
    squared_sums = (
        squared_integral[template_height:, template_width:]
        - squared_integral[:-template_height, template_width:]
        - squared_integral[template_height:, :-template_width]
        + squared_integral[:-template_height, :-template_width]
    )
    pixel_count = template_height * template_width
    window_variance = np.maximum(squared_sums - (sums * sums) / pixel_count, 0.0)
    denominator = np.sqrt(window_variance * template_variance)
    scores = np.divide(
        numerator,
        denominator,
        out=np.full(numerator.shape, -np.inf),
        where=denominator > 0,
    )

    row, column = np.unravel_index(np.argmax(scores), scores.shape)
    score = float(scores[row, column])
    if not np.isfinite(score) or score < threshold:
        return None

    return Match(
        center=(int(column + template_width // 2), int(row + template_height // 2)),
        score=score,
    )
