"""Module 1: Preprocessing & ROI extraction."""

from typing import Tuple
import cv2
import numpy as np

from core.schemas import RoiConfig


def ensure_odd(k: int) -> int:
    return k if k % 2 == 1 else k + 1


def compute_roi_box(width: int, height: int, roi: RoiConfig) -> Tuple[int, int, int, int]:
    """Return pixel ROI (x, y, w, h) clamped to image bounds."""
    if not roi.enabled:
        return 0, 0, width, height

    x = max(0, min(width - 2, int(width * roi.x_pct)))
    y = max(0, min(height - 2, int(height * roi.y_pct)))
    w = max(2, min(width - x, int(width * roi.w_pct)))
    h = max(2, min(height - y, int(height * roi.h_pct)))
    return x, y, w, h


def preprocess_roi(
    frame: np.ndarray,
    roi_box: Tuple[int, int, int, int],
    blur_kernel: int = 5,
    use_clahe: bool = True,
    clahe_clip: float = 2.0,
) -> np.ndarray:
    """Crop ROI, convert to grayscale, normalize lighting (CLAHE), and denoise."""
    x, y, w, h = roi_box
    crop = frame[y:y + h, x:x + w]
    gray = cv2.cvtColor(crop, cv2.COLOR_BGR2GRAY) if crop.ndim == 3 else crop.copy()

    if use_clahe:
        clahe = cv2.createCLAHE(clipLimit=clahe_clip, tileGridSize=(8, 8))
        gray = clahe.apply(gray)

    k = ensure_odd(max(1, blur_kernel))
    if k > 1:
        gray = cv2.GaussianBlur(gray, (k, k), 0)

    return gray
