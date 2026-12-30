# Kế hoạch Nâng cấp UI & Mô phỏng 3D (`IVIS`)

Mục tiêu: Loại bỏ toàn bộ tên biến kỹ thuật thô ("AI slop") khỏi giao diện vận hành, sửa lỗi bố cục 3D, và nâng cấp mô hình 3D băng chuyền + cánh tay Robot trực quan chuẩn công nghiệp.

---

## 1. Sửa lại Giao diện Vận hành (Operator-Friendly HMI)

### 1.1. Loại bỏ tên biến code khỏi Dropdown & Nút bấm
| Chỗ cũ (Khó hiểu) | Chỗ mới (Rõ nghĩa cho người vận hành) |
| :--- | :--- |
| `rule_based` / `dl_onnx` / `hybrid` | **Thuật toán hình học (Rule-Based)** / **AI Deep Learning (ONNX)** / **Kết hợp (Rule + AI)** |
| `adaptive` / `otsu` / `fixed` | **Tự động theo vùng** / **Tự động toàn ảnh** / **Ngưỡng cố định** |
| `demo_parts_v1 (Demo Metal Parts...)` | **Linh kiện kim loại (Mẫu demo)** / **Kiểm tra mạch PCB** |
| `Single Trigger` | **Kiểm tra 1 sản phẩm** |
| `Auto Run / Stop` | **Chạy tự động** / **Dừng băng chuyền** |
| `Load Folder` | **Chọn thư mục ảnh** |
| `Check Engine` | Tự động kiểm tra ngầm (chỉ hiện đèn **Xanh: Sẵn sàng** / **Đỏ: Mất kết nối**) |

### 1.2. Gom nhóm bảng điều khiển bên phải cho gọn
Thay vì dàn trải hàng loạt thanh trượt khó hiểu:
1. **Nhóm 1 — Chọn kịch bản (Recipe):** Dropdown chọn loại sản phẩm + nút **Lưu cấu hình**.
2. **Nhóm 2 — Kết quả & Thống kê ca:** Badge **ĐẠT (OK)** / **LỖI (NG)** to rõ, thời gian xử lý (`ms`), tọa độ Robot `(X, Y, Góc)` và 4 ô **Tổng / Đạt / Lỗi / Tỷ lệ đạt (%)**.
3. **Nhóm 3 — Cài đặt nhanh (3 thông số chính):**
   - Chế độ kiểm tra
   - Độ nhạy phát hiện lỗi (Ngưỡng sáng)
   - Kích thước lỗi nhỏ nhất (pixel)
4. **Nhóm 4 — Cài đặt kỹ thuật nâng cao (Thu gọn trong `Expander` — mặc định đóng):**
   - Bộ lọc nhiễu (Blur / Morphology), Cân bằng sáng (CLAHE), Vùng kiểm tra (ROI), Tỷ lệ `mm/pixel`, Tốc độ băng chuyền, Gửi TCP sang PLC.
5. **Nhóm 5 — Lịch sử kiểm tra gần nhất:** Bảng gọn hiển thị giờ, tên ảnh, OK/NG.

---

## 2. Sửa & Nâng cấp Khung Mô phỏng 3D Dây chuyền & Robot

### 2.1. Sửa triệt để các lỗi 3D hiện tại
1. **Xóa thanh xám dọc che giữa màn hình:** Thanh đó là cột trụ Camera đang đặt nhầm ở `z = +1.05` (mặt trước). Sẽ chuyển khung giá đỡ Camera ra **mặt sau (`z = -1.05`)** để tầm nhìn vào băng chuyền thông thoáng hoàn toàn.
2. **Sửa cánh tay Robot bị chìm vào thùng đỏ:**
   - Tính lại góc khớp nghỉ (`Idle`) hướng **lên trên** (`Shoulder = +65°`, `Elbow = -110°`) giống cánh tay Robot công nghiệp 6 trục (ABB/KUKA), đứng trên bệ độc lập phía sau băng chuyền.
   - Dời **Thùng chứa hàng lỗi (NG Bin)** sang góc phải phía trước (`x = +2.6, z = +1.6`) để không bao giờ va chạm với tay Robot khi nghỉ.
   - Nâng cấp tạo hình Robot: thêm **khớp trụ xoay (Cylinder joints)**, thân cánh tay nhiều đoạn rõ nét, và **ngàm kẹp (2-finger gripper)** đóng/mở khi gắp.

### 2.2. Hiển thị rõ Sản phẩm OK vs NG trên chính mô hình 3D
- **Dán Texture ảnh thực tế lên mặt trên của khối 3D:** Thay vì khối hộp xám trơn giống hệt nhau, mặt trên của khối sản phẩm 3D sẽ hiển thị **chính hình ảnh 2D đang kiểm tra** (có đốm lỗi thật nếu là NG, sạch sẽ nếu là OK), kết hợp viền phát sáng **Xanh (OK)** / **Đỏ (NG)** sau khi đi qua vùng quét của Camera.
- **Tạo cảm giác băng chuyền chạy thật:** Thêm các vạch ngang chuyển động trên mặt băng tải và con lăn hai đầu.

---

## 3. Lộ trình thực hiện sau khi bạn duyệt Plan
1. Cập nhật `MainViewModel.cs` & `MainWindow.xaml` (tách Display Name thân thiện, gom nhóm `Expander` Nâng cao).
2. Viết lại `RobotConveyor3DControl.xaml.cs` (dời cột Camera ra sau, sửa khớp Robot hướng lên không xuyên thùng, thêm khớp trụ + kẹp + dán texture ảnh sản phẩm lên khối 3D + vạch băng chuyền chuyển động).
3. Build lại `.NET 10 WPF` và test thực tế trước khi bàn giao bạn nghiệm thu.
