"""Module 2: Rule-Based Machine Vision inspection (Threshold, Morphology, Contour Analysis)."""

from typing import List, Tuple
import cv2
import numpy as np

from core.schemas import DefectItem, RuleParams
from modules.preprocessing import ensure_odd


def detect_defects_rule_based(
    gray_roi: np.ndarray,
    roi_offset: Tuple[int, int],
    params: RuleParams,
) -> Tuple[List[DefectItem], np.ndarray]:
    """Run thresholding, morphological filtering, and contour area analysis."""
    thresh_type = cv2.THRESH_BINARY_INV if params.invert_binary else cv2.THRESH_BINARY

    if params.threshold_mode == "adaptive":
        binary = cv2.adaptiveThreshold(
            gray_roi,
            255,
            cv2.ADAPTIVE_THRESH_GAUSSIAN_C,
            thresh_type,
            21,
            5,
        )
    elif params.threshold_mode == "otsu":
        _, binary = cv2.threshold(gray_roi, 0, 255, thresh_type | cv2.THRESH_OTSU)
    else:
        _, binary = cv2.threshold(gray_roi, params.fixed_threshold, 255, thresh_type)

    mk = ensure_odd(max(1, params.morph_kernel))
    if mk > 1:
        kernel = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (mk, mk))
        binary = cv2.morphologyEx(binary, cv2.MORPH_OPEN, kernel)
        binary = cv2.morphologyEx(binary, cv2.MORPH_CLOSE, kernel)

    contours, _ = cv2.findContours(binary, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    ox, oy = roi_offset
    defects: List[DefectItem] = []

    for cnt in contours:
        area = float(cv2.contourArea(cnt))
        if params.min_defect_area <= area <= params.max_defect_area:
            x, y, w, h = cv2.boundingRect(cnt)
            moments = cv2.moments(cnt)
            if moments["m00"] > 0:
                cx = float(moments["m10"] / moments["m00"]) + ox
                cy = float(moments["m01"] / moments["m00"]) + oy
            else:
                cx = x + w / 2.0 + ox
                cy = y + h / 2.0 + oy

            defects.append(
                DefectItem(
                    id=len(defects) + 1,
                    x=x + ox,
                    y=y + oy,
                    w=w,
                    h=h,
                    area=round(area, 1),
                    cx=round(cx, 1),
                    cy=round(cy, 1),
                    label="DEFECT",
                )
            )

    return defects, binary
