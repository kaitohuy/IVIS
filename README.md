# Industrial Vision Inspection Studio (IVIS)

Phần mềm trạm kiểm tra ngoại quan, đo lường và định vị sản phẩm công nghiệp chạy trên Windows IPC, thiết kế theo kiến trúc **2 lớp tách biệt (Separation of Concerns)**:
- **Layer 1 — Desktop HMI (C# WPF `.NET 10 LTS`, MVVM):** Giao diện vận hành, Recipe Management (JSON), Dashboard Yield Rate, SQLite Logging, Export CSV, tự động lưu ảnh NG, gửi tọa độ qua TCP/IP tới PLC/Robot, và **Mô phỏng 3D Dây chuyền & Cánh tay Robot (`Viewport3D`)**.
- **Layer 2 — Vision Engine (Python + FastAPI + OpenCV + ONNX Runtime):**
  - **Module 1 (Preprocessing & ROI):** Crop ROI, Grayscale, CLAHE, Gaussian Blur.
  - **Module 2 (Rule-Based Inspection):** Adaptive / Otsu / Fixed Threshold, Morphology, Contour Area Analysis.
  - **Module 3 (Calibration & Pose):** Hiệu chuẩn bàn cờ (`cv2.calibrateCamera` -> `.npz`), khử méo ảnh (`undistort`) và quy đổi tọa độ tâm + góc xoay `(X_mm, Y_mm, Angle_deg)`.
  - **Module 4 (Deep Learning):** Hỗ trợ YOLOv8 xuất **ONNX Runtime** (chạy CPU độc lập, hỗ trợ chế độ `rule_based`, `dl_onnx`, hoặc `hybrid`).

## Demo Thực tế (Dây chuyền 3D + Robot Pick & Place + Xử lý ảnh)

![IVIS Live 3D Conveyor & Robot Demo](docs/images/ivis_live_demo.gif)

| Giao diện HMI `.NET 10 WPF` | Sản phẩm Đạt (`OK`) | Sản phẩm Lỗi (`NG`) + Pose |
| :---: | :---: | :---: |
| ![IVIS HMI Live](docs/images/ivis_hmi_live.png) | ![OK Inspection](docs/images/demo_ok_result.jpg) | ![NG Inspection](docs/images/demo_ng_result.jpg) |

## Kiến trúc hệ thống

```mermaid
flowchart LR
    SIM["Simulation / Camera"] --> HMI["C# WPF HMI (.NET 10)"]
    HMI -- "HTTP Multipart (127.0.0.1:8000)" --> VE["Python Vision Engine (FastAPI + OpenCV + ONNX)"]
    VE -- "JSON (OK/NG, Defects, Pose X/Y/Angle) + Overlay" --> HMI
    HMI --> DB["SQLite + NG Images + CSV"]
    HMI -- "TCP/IP Socket (127.0.0.1:9000)" --> PLC["PLC / Pick-and-Place Robot"]
```

## Chạy nhanh (1-Click Scripts)

1. Khởi chạy **Python Vision Engine**: double-click [run_engine.bat](run_engine.bat) (API docs tại `http://127.0.0.1:8000/docs`).
2. *(Tùy chọn)* Khởi chạy **PLC/Robot TCP Simulator**: double-click [run_plc_sim.bat](run_plc_sim.bat) (lắng nghe tại `127.0.0.1:9000`).
3. Khởi chạy **Desktop HMI (.NET 10 WPF)**: double-click [run_hmi.bat](run_hmi.bat).

## Tài liệu kỹ thuật

- [Hướng dẫn chọn Camera, Lens & Đèn](docs/optical_lighting_guide.md)
- [Kịch bản quay video demo 2 phút](docs/demo_script.md)
