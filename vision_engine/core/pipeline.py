"""Core Vision Pipeline orchestrating Preprocessing, Rule-Based, Calibration/Pose, and ONNX DL."""

import base64
from typing import Tuple
import cv2
import numpy as np

from core.schemas import InspectionResponse, PoseResult, RuleParams, TimingBreakdown
from core.timer import StageTimer
from modules.calibration import estimate_part_pose, undistort_if_available
from modules.dl_onnx import onnx_detector
from modules.preprocessing import compute_roi_box, preprocess_roi
from modules.rule_based import detect_defects_rule_based


def render_overlay(
    frame: np.ndarray,
    roi_box: Tuple[int, int, int, int],
    response_status: str,
    defects,
    pose: PoseResult,
    total_ms: float,
) -> np.ndarray:
    """Draw ROI, defect boxes, part pose crosshair, and OK/NG banner."""
    vis = frame.copy()
    rx, ry, rw, rh = roi_box
    cv2.rectangle(vis, (rx, ry), (rx + rw, ry + rh), (255, 220, 0), 2)

    if pose.found:
        px, py = int(pose.x_px), int(pose.y_px)
        cv2.drawMarker(vis, (px, py), (0, 255, 0), cv2.MARKER_CROSS, 18, 2)
        cv2.putText(
            vis,
            f"Pose: ({pose.x_mm:.1f}, {pose.y_mm:.1f})mm {pose.angle_deg:.1f}deg",
            (max(10, px - 90), max(75, py - 14)),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.48,
            (0, 255, 0),
            1,
            cv2.LINE_AA,
        )

    for d in defects:
        color = (0, 0, 255) if d.confidence is None else (0, 140, 255)
        cv2.rectangle(vis, (d.x, d.y), (d.x + d.w, d.y + d.h), color, 2)
        cv2.circle(vis, (int(d.cx), int(d.cy)), 3, (0, 255, 255), -1)
        tag = f"{d.label} ({int(d.area)}px)" if d.confidence is None else f"{d.label} {d.confidence:.2f}"
        cv2.putText(vis, tag, (d.x, max(18, d.y - 6)), cv2.FONT_HERSHEY_SIMPLEX, 0.48, color, 1, cv2.LINE_AA)

    banner_color = (34, 139, 34) if response_status == "OK" else (0, 0, 200)
    cv2.rectangle(vis, (10, 10), (290, 54), banner_color, -1)
    cv2.putText(
        vis,
        f"{response_status} | {len(defects)} NG | {total_ms:.1f} ms",
        (20, 39),
        cv2.FONT_HERSHEY_SIMPLEX,
        0.65,
        (255, 255, 255),
        2,
        cv2.LINE_AA,
    )
    return vis


def run_inspection_pipeline(frame: np.ndarray, params: RuleParams, include_image: bool = True) -> InspectionResponse:
    timer = StageTimer()

    with timer.measure("calib_ms"):
        if params.use_calibration:
            frame, calib_mm_px = undistort_if_available(frame)
            mm_per_px = calib_mm_px if calib_mm_px is not None else params.mm_per_pixel
        else:
            mm_per_px = params.mm_per_pixel

    h, w = frame.shape[:2]
    roi_box = compute_roi_box(w, h, params.roi)

    with timer.measure("preprocess_ms"):
        gray_roi = preprocess_roi(
            frame,
            roi_box,
            blur_kernel=params.blur_kernel,
            use_clahe=params.use_clahe,
            clahe_clip=params.clahe_clip,
        )

    defects = []
    with timer.measure("rule_ms"):
        if params.inspection_mode in ("rule_based", "hybrid"):
            rule_defects, _ = detect_defects_rule_based(gray_roi, (roi_box[0], roi_box[1]), params)
            defects.extend(rule_defects)

    with timer.measure("dl_ms"):
        if params.inspection_mode in ("dl_onnx", "hybrid"):
            dl_defects = onnx_detector.detect(frame, params.onnx_model_path, params.onnx_conf_threshold)
            for idx, d in enumerate(dl_defects, start=len(defects) + 1):
                d.id = idx
            defects.extend(dl_defects)

    pose = estimate_part_pose(frame, roi_box, mm_per_px)
    status = "OK" if len(defects) <= params.max_allowed_defects else "NG"

    encoded_img = None
    with timer.measure("render_ms"):
        if include_image:
            prelim_ms = sum(timer.stages.values())
            annotated = render_overlay(frame, roi_box, status, defects, pose, prelim_ms)
            ok, buf = cv2.imencode(".jpg", annotated, [int(cv2.IMWRITE_JPEG_QUALITY), 88])
            if ok:
                encoded_img = base64.b64encode(buf.tobytes()).decode("ascii")

    timing = TimingBreakdown(
        preprocess_ms=timer.stages.get("preprocess_ms", 0.0),
        rule_ms=timer.stages.get("rule_ms", 0.0),
        dl_ms=timer.stages.get("dl_ms", 0.0),
        calib_ms=timer.stages.get("calib_ms", 0.0),
        render_ms=timer.stages.get("render_ms", 0.0),
        total_ms=timer.total_ms(),
    )

    return InspectionResponse(
        status=status,
        defect_count=len(defects),
        defects=defects,
        pose=pose,
        timing=timing,
        image_width=w,
        image_height=h,
        annotated_image_base64=encoded_img,
    )
