"""FastAPI Vision Engine server for Industrial Vision Inspection Studio (IVIS)."""

import json
import os
import cv2
import numpy as np
from fastapi import FastAPI, File, Form, HTTPException, UploadFile
from pydantic import BaseModel

from core.pipeline import run_inspection_pipeline
from core.schemas import InspectionResponse, RuleParams
from modules.calibration import calibrate_from_checkerboard_folder

app = FastAPI(title="IVIS Vision Engine", version="1.2.0")


class CalibrateRequest(BaseModel):
    images_folder: str
    board_cols: int = 9
    board_rows: int = 6
    square_size_mm: float = 20.0


@app.get("/health")
def health():
    return {"status": "ok", "engine": "IVIS-Python-OpenCV-ONNX"}


@app.post("/calibrate")
def calibrate(req: CalibrateRequest):
    if not os.path.isdir(req.images_folder):
        raise HTTPException(status_code=400, detail=f"Folder not found: {req.images_folder}")
    try:
        return calibrate_from_checkerboard_folder(
            req.images_folder, req.board_cols, req.board_rows, req.square_size_mm
        )
    except Exception as exc:
        raise HTTPException(status_code=422, detail=str(exc))


@app.post("/inspect", response_model=InspectionResponse)
async def inspect_image(
    file: UploadFile = File(...),
    params_json: str = Form("{}"),
    include_image: bool = Form(True),
):
    raw_bytes = await file.read()
    if not raw_bytes:
        raise HTTPException(status_code=400, detail="Empty image payload.")

    arr = np.frombuffer(raw_bytes, dtype=np.uint8)
    frame = cv2.imdecode(arr, cv2.IMREAD_COLOR)
    if frame is None:
        raise HTTPException(status_code=400, detail="Invalid or corrupted image format.")

    try:
        params_dict = json.loads(params_json) if params_json else {}
        params = RuleParams(**params_dict)
    except Exception as exc:
        raise HTTPException(status_code=422, detail=f"Invalid params_json: {exc}")

    return run_inspection_pipeline(frame, params, include_image=include_image)


if __name__ == "__main__":
    import uvicorn

    uvicorn.run("main:app", host="127.0.0.1", port=8000, reload=False)
