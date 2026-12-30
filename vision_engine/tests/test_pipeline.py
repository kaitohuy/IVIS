"""Unit tests for IVIS Vision Engine (Rule-Based, Calibration/Pose, ONNX fallback)."""

import os
import sys
import numpy as np
import cv2

sys.path.insert(0, os.path.abspath(os.path.join(os.path.dirname(__file__), "..")))

from core.pipeline import run_inspection_pipeline
from core.schemas import RoiConfig, RuleParams
from modules.calibration import estimate_part_pose


def make_clean_part_image() -> np.ndarray:
    img = np.full((480, 640, 3), 220, dtype=np.uint8)
    cv2.rectangle(img, (80, 80), (560, 400), (140, 140, 140), -1)
    return img


def test_ok_part_returns_ok_and_fast_cycle_time():
    img = make_clean_part_image()
    params = RuleParams(threshold_mode="fixed", fixed_threshold=120, invert_binary=True, min_defect_area=100)
    res = run_inspection_pipeline(img, params, include_image=True)

    assert res.status == "OK"
    assert res.defect_count == 0
    assert res.timing.total_ms < 100.0
    assert res.annotated_image_base64 is not None


def test_ng_part_with_dark_defect_returns_ng():
    img = make_clean_part_image()
    cv2.circle(img, (320, 240), 22, (20, 20, 20), -1)
    params = RuleParams(
        threshold_mode="fixed",
        fixed_threshold=120,
        invert_binary=True,
        min_defect_area=150,
        roi=RoiConfig(enabled=True, x_pct=0.15, y_pct=0.15, w_pct=0.7, h_pct=0.7),
    )
    res = run_inspection_pipeline(img, params, include_image=False)

    assert res.status == "NG"
    assert res.defect_count == 1
    assert res.defects[0].area > 1000
    assert res.timing.total_ms < 100.0


def test_pose_estimation_returns_mm_coordinates():
    img = make_clean_part_image()
    pose = estimate_part_pose(img, (0, 0, 640, 480), mm_per_pixel=0.1)
    assert pose.found is True
    assert 30.0 <= pose.x_mm <= 34.0
    assert 22.0 <= pose.y_mm <= 26.0


def test_hybrid_mode_without_onnx_file_does_not_crash():
    img = make_clean_part_image()
    params = RuleParams(inspection_mode="hybrid", onnx_model_path="non_existent.onnx")
    res = run_inspection_pipeline(img, params, include_image=False)
    assert res.status in ("OK", "NG")
