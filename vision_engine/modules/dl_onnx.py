"""Module 4: Deep Learning Surface Defect Detection via YOLOv8 ONNX Runtime (CPU)."""

import os
from typing import List, Tuple
import cv2
import numpy as np

from core.schemas import DefectItem

try:
    import onnxruntime as ort
    HAS_ORT = True
except ImportError:
    HAS_ORT = False


class OnnxDefectDetector:
    def __init__(self) -> None:
        self._sessions = {}

    def _get_session(self, model_path: str):
        if not HAS_ORT:
            return None
        if model_path not in self._sessions:
            self._sessions[model_path] = ort.InferenceSession(
                model_path, providers=["CPUExecutionProvider"]
            )
        return self._sessions[model_path]

    def detect(
        self,
        frame: np.ndarray,
        model_path: str,
        conf_threshold: float = 0.35,
        iou_threshold: float = 0.45,
    ) -> List[DefectItem]:
        if not model_path or not os.path.exists(model_path):
            return []

        session = self._get_session(model_path)
        if session is None:
            return []

        input_meta = session.get_inputs()[0]
        input_name = input_meta.name
        shape = input_meta.shape
        in_h = int(shape[2]) if isinstance(shape[2], int) else 640
        in_w = int(shape[3]) if isinstance(shape[3], int) else 640

        orig_h, orig_w = frame.shape[:2]
        resized = cv2.resize(frame, (in_w, in_h))
        rgb = cv2.cvtColor(resized, cv2.COLOR_BGR2RGB).astype(np.float32) / 255.0
        blob = np.transpose(rgb, (2, 0, 1))[None, ...]

        outputs = session.run(None, {input_name: blob})
        preds = np.squeeze(outputs[0])
        if preds.ndim == 2 and preds.shape[0] < preds.shape[1]:
            preds = preds.T  # (N, 4 + num_classes)

        boxes: List[List[int]] = []
        scores: List[float] = []
        class_ids: List[int] = []

        scale_x = orig_w / float(in_w)
        scale_y = orig_h / float(in_h)

        for row in preds:
            cls_scores = row[4:]
            cls_id = int(np.argmax(cls_scores))
            conf = float(cls_scores[cls_id])
            if conf < conf_threshold:
                continue

            cx, cy, w, h = row[:4]
            x1 = int((cx - w / 2.0) * scale_x)
            y1 = int((cy - h / 2.0) * scale_y)
            bw = int(w * scale_x)
            bh = int(h * scale_y)
            boxes.append([x1, y1, bw, bh])
            scores.append(conf)
            class_ids.append(cls_id)

        if not boxes:
            return []

        indices = cv2.dnn.NMSBoxes(boxes, scores, conf_threshold, iou_threshold)
        defects: List[DefectItem] = []
        for idx in np.array(indices).flatten():
            x, y, bw, bh = boxes[idx]
            x = max(0, x)
            y = max(0, y)
            defects.append(
                DefectItem(
                    id=len(defects) + 1,
                    x=x,
                    y=y,
                    w=bw,
                    h=bh,
                    area=float(bw * bh),
                    cx=round(x + bw / 2.0, 1),
                    cy=round(y + bh / 2.0, 1),
                    label=f"DL_CLS_{class_ids[idx]}",
                    confidence=round(scores[idx], 3),
                )
            )
        return defects


onnx_detector = OnnxDefectDetector()
