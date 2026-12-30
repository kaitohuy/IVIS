"""Module 3: Camera Calibration (Checkerboard), Undistortion, and Pixel-to-mm Pose Estimation."""

import glob
import os
from typing import Optional, Tuple
import cv2
import numpy as np

from core.schemas import PoseResult

DEFAULT_CALIB_PATH = os.path.abspath(
    os.path.join(os.path.dirname(__file__), "..", "..", "calibration", "camera_calib_default.npz")
)


def calibrate_from_checkerboard_folder(
    images_folder: str,
    board_cols: int = 9,
    board_rows: int = 6,
    square_size_mm: float = 20.0,
    output_npz: str = DEFAULT_CALIB_PATH,
) -> dict:
    """Calibrate camera intrinsics from checkerboard images and compute mm_per_pixel."""
    pattern_size = (board_cols, board_rows)
    objp = np.zeros((board_rows * board_cols, 3), np.float32)
    objp[:, :2] = np.mgrid[0:board_cols, 0:board_rows].T.reshape(-1, 2) * square_size_mm

    objpoints = []
    imgpoints = []
    img_shape = None
    px_per_square_samples = []

    image_files = []
    for ext in ("*.png", "*.jpg", "*.jpeg", "*.bmp"):
        image_files.extend(glob.glob(os.path.join(images_folder, ext)))
    image_files.sort()

    for path in image_files:
        img = cv2.imread(path)
        if img is None:
            continue
        gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
        img_shape = gray.shape[::-1]
        found, corners = cv2.findChessboardCorners(gray, pattern_size, None)
        if found:
            criteria = (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 30, 0.001)
            refined = cv2.cornerSubPix(gray, corners, (11, 11), (-1, -1), criteria)
            objpoints.append(objp)
            imgpoints.append(refined)
            # Estimate pixel distance between adjacent corners
            d = np.linalg.norm(refined[1][0] - refined[0][0])
            if d > 1.0:
                px_per_square_samples.append(d)

    if len(objpoints) < 3 or img_shape is None:
        raise ValueError(f"Need at least 3 valid checkerboard images; found {len(objpoints)}.")

    ret, mtx, dist, _, _ = cv2.calibrateCamera(objpoints, imgpoints, img_shape, None, None)
    mm_per_pixel = float(square_size_mm / np.mean(px_per_square_samples)) if px_per_square_samples else 0.05

    os.makedirs(os.path.dirname(output_npz), exist_ok=True)
    np.savez(output_npz, camera_matrix=mtx, dist_coeffs=dist, mm_per_pixel=np.array([mm_per_pixel]))

    return {
        "reprojection_error": round(float(ret), 4),
        "images_used": len(objpoints),
        "mm_per_pixel": round(mm_per_pixel, 6),
        "saved_to": output_npz,
    }


def load_calibration(calib_path: str = DEFAULT_CALIB_PATH) -> Optional[Tuple[np.ndarray, np.ndarray, float]]:
    if not os.path.exists(calib_path):
        return None
    data = np.load(calib_path)
    mtx = data["camera_matrix"]
    dist = data["dist_coeffs"]
    mm_per_px = float(data["mm_per_pixel"][0]) if "mm_per_pixel" in data else 0.05
    return mtx, dist, mm_per_px


def undistort_if_available(frame: np.ndarray, calib_path: str = DEFAULT_CALIB_PATH) -> Tuple[np.ndarray, Optional[float]]:
    calib = load_calibration(calib_path)
    if calib is None:
        return frame, None
    mtx, dist, mm_per_px = calib
    return cv2.undistort(frame, mtx, dist, None, mtx), mm_per_px


def estimate_part_pose(frame: np.ndarray, roi_box: Tuple[int, int, int, int], mm_per_pixel: float) -> PoseResult:
    """Locate primary part contour inside ROI and return (X_mm, Y_mm, Angle_deg) for Robot Pick & Place."""
    rx, ry, rw, rh = roi_box
    crop = frame[ry:ry + rh, rx:rx + rw]
    if crop.size == 0:
        return PoseResult(found=False)

    gray = cv2.cvtColor(crop, cv2.COLOR_BGR2GRAY) if crop.ndim == 3 else crop
    blurred = cv2.GaussianBlur(gray, (5, 5), 0)
    _, binary = cv2.threshold(blurred, 0, 255, cv2.THRESH_BINARY_INV | cv2.THRESH_OTSU)
    contours, _ = cv2.findContours(binary, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)

    if not contours:
        return PoseResult(found=False)

    largest = max(contours, key=cv2.contourArea)
    if cv2.contourArea(largest) < 500:
        return PoseResult(found=False)

    rect = cv2.minAreaRect(largest)
    (cx_local, cy_local), _, angle = rect
    cx_px = float(cx_local + rx)
    cy_px = float(cy_local + ry)

    return PoseResult(
        found=True,
        x_px=round(cx_px, 2),
        y_px=round(cy_px, 2),
        x_mm=round(cx_px * mm_per_pixel, 2),
        y_mm=round(cy_px * mm_per_pixel, 2),
        angle_deg=round(float(angle), 2),
    )
