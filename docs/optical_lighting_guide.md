# Hướng dẫn Lựa chọn Camera, Lens & Đèn (Optical & Lighting Guide)

Tài liệu tham khảo nhanh cho kỹ sư triển khai trạm Vision công nghiệp với phần mềm **IVIS**:

## 1. Tính toán Độ phân giải & Field of View (FOV)
- **Công thức độ phân giải không gian (`mm/pixel`):**
  $$\text{Resolution (mm/px)} = \frac{\text{FOV}_{\text{width}} (\text{mm})}{\text{Sensor}_{\text{width}} (\text{px})}$$
- **Quy tắc thực tế:** Để phát hiện ổn định một lỗi nhỏ nhất có kích thước $d_{\min}$ (mm), cần ít nhất **3–5 pixels** trên $d_{\min}$.
  - Ví dụ: Kiểm tra vết xước/đứt mạch $0.1\text{ mm}$ trên PCB $100 \times 100\text{ mm}$ ➔ Cần `mm/px <= 0.025 mm/px` ➔ Độ phân giải camera tối thiểu `4000 px` (12MP) hoặc thu hẹp FOV bằng lens tiêu cự lớn hơn.

## 2. Lựa chọn Ống kính (Lens)
- **C-Mount Standard Lens (8mm / 12mm / 16mm / 25mm / 35mm):** Dùng cho kiểm tra ngoại quan tổng quát, đọc mã vạch, định vị robot (kết hợp `cv2.calibrateCamera` để khử méo biên *barrel/pincushion distortion*).
- **Telecentric Lens:** Dùng khi cần **đo kích thước chính xác cao** (sai số < 0.02 mm) vì triệt tiêu lỗi phối cảnh (perspective error) khi chiều cao vật thể thay đổi.

## 3. Lựa chọn Chiếu sáng (Industrial Lighting)
| Bài toán | Loại đèn khuyến nghị | Mục đích |
| :--- | :--- | :--- |
| Đo kích thước ngoài / đếm lỗ khoan | **Backlight (Đèn nền)** | Tạo tương phản đen-trắng tuyệt đối (silhouette), ít phụ thuộc nhiễu bề mặt. |
| Kiểm tra linh kiện PCB / ký tự | **Ring Light (góc thấp/cao)** | Chiếu đều bề mặt, làm nổi cạnh hàn và ký tự khắc laser. |
| Bề mặt kim loại bóng / cong | **Dome Light / Coaxial Light** | Triệt tiêu lóa (glare/specular reflection) trước khi đưa vào CLAHE & Threshold. |
