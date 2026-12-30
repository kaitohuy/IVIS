# Kịch bản Quay Video Demo 2 Phút (Portfolio / Phỏng vấn)

- **0:00 – 0:25 | Giới thiệu kiến trúc:** Mở README & giải thích mô hình 2 lớp tách biệt: **C# WPF (.NET 10 LTS, MVVM)** cho vận hành công nghiệp ↔ **Python FastAPI + OpenCV + ONNX Runtime** cho xử lý ảnh độ trễ thấp.
- **0:25 – 1:05 | Demo Simulation Mode & Rule-Based + Recipe:**
  - Chạy `run_engine.bat`, `run_plc_sim.bat`, `run_hmi.bat`.
  - Chọn recipe `demo_parts_v1`, bấm **Auto Run / Stop** trên bộ ảnh mẫu (`OK` / `NG`).
  - Chỉnh thử slider `Min Defect Area` / `Fixed Threshold` real-time và bấm **Save** lưu Recipe JSON.
- **1:05 – 1:35 | Demo Calibration (`px -> mm`) & Robot/PLC TCP:**
  - Chỉ vào khung **Inspection Result & Robot Pose** hiển thị tọa độ `X (mm), Y (mm), Angle (°)` và crosshair trên ảnh kết quả.
  - Chỉ sang terminal **PLC/Robot Simulator** đang nhận gói tin `RESULT,OK,32.00,24.00,-90.00` theo thời gian thực.
- **1:35 – 2:00 | Truy xuất chất lượng (SQLite, Ảnh NG, CSV) & Hybrid ONNX:**
  - Chỉ danh sách **Recent Logs (SQLite)**, mở thư mục `data/ng_images/` chứa ảnh lỗi tự động lưu, và bấm **Export CSV**.
  - Giới thiệu chế độ `hybrid` (`Rule-Based + YOLOv8 ONNX`) để kết hợp phát hiện lỗi bề mặt phức tạp.
