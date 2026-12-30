"""Pydantic schemas for Vision Engine inspection requests and responses."""

from typing import List, Literal, Optional
from pydantic import BaseModel, Field


class RoiConfig(BaseModel):
    enabled: bool = False
    x_pct: float = Field(0.1, ge=0.0, le=0.95)
    y_pct: float = Field(0.1, ge=0.0, le=0.95)
    w_pct: float = Field(0.8, ge=0.05, le=1.0)
    h_pct: float = Field(0.8, ge=0.05, le=1.0)


class RuleParams(BaseModel):
    inspection_mode: Literal["rule_based", "dl_onnx", "hybrid"] = "rule_based"
    blur_kernel: int = Field(5, ge=1, le=31)
    use_clahe: bool = True
    clahe_clip: float = Field(2.0, ge=0.5, le=8.0)
    threshold_mode: Literal["adaptive", "otsu", "fixed"] = "adaptive"
    fixed_threshold: int = Field(127, ge=0, le=255)
    invert_binary: bool = True
    morph_kernel: int = Field(3, ge=1, le=15)
    min_defect_area: int = Field(120, ge=1, le=100000)
    max_defect_area: int = Field(50000, ge=10, le=2000000)
    max_allowed_defects: int = Field(0, ge=0, le=100)
    mm_per_pixel: float = Field(0.05, ge=0.0001, le=10.0)
    use_calibration: bool = False
    onnx_model_path: str = ""
    onnx_conf_threshold: float = Field(0.35, ge=0.05, le=0.95)
    roi: RoiConfig = Field(default_factory=RoiConfig)


class DefectItem(BaseModel):
    id: int
    x: int
    y: int
    w: int
    h: int
    area: float
    cx: float
    cy: float
    label: str = "DEFECT"
    confidence: Optional[float] = None


class PoseResult(BaseModel):
    found: bool = False
    x_px: float = 0.0
    y_px: float = 0.0
    x_mm: float = 0.0
    y_mm: float = 0.0
    angle_deg: float = 0.0


class TimingBreakdown(BaseModel):
    preprocess_ms: float
    rule_ms: float
    dl_ms: float = 0.0
    calib_ms: float = 0.0
    render_ms: float
    total_ms: float


class InspectionResponse(BaseModel):
    status: Literal["OK", "NG"]
    defect_count: int
    defects: List[DefectItem]
    pose: PoseResult = Field(default_factory=PoseResult)
    timing: TimingBreakdown
    image_width: int
    image_height: int
    annotated_image_base64: Optional[str] = None
