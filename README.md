# FastFoodHub - Hệ thống quản lý đặt món ăn nhanh

Chào mừng thầy cô đến với dự án **FastFoodHub**. Đây là hệ thống quản lý cửa hàng thức ăn nhanh với kiến trúc hoàn chỉnh bao gồm giao diện người dùng (Frontend) và ứng dụng API backend (ASP.NET Core).

Dự án đã được tái cấu trúc hoàn toàn để nâng cao hiệu năng, chuẩn hóa cơ sở dữ liệu và bảo mật thông tin theo chuẩn quốc tế.

---

## 🛠️ Tính năng nổi bật đã tối ưu hóa
1. **Chuẩn hóa cơ sở dữ liệu (Master-Detail):** Tách cấu trúc bảng đơn hàng phẳng thành quan hệ 1-N giữa bảng Đơn hàng chính (`orders`) và Chi tiết đơn hàng (`order_details`).
2. **Phân quyền người dùng (Many-to-Many RBAC):** Chuẩn hóa phân quyền nhiều vai trò thông qua quan hệ Nhiều-Nhiều giữa bảng người dùng (`users`), bảng vai trò (`roles`), và bảng trung gian (`user_roles`).
3. **Bảo mật thanh toán (PCI-DSS compliance):** Loại bỏ hoàn toàn các thông tin thẻ nhạy cảm như số thẻ (`CardNo`), mã bảo mật (`CvvNo`), thay bằng mã giao dịch ngẫu nhiên và metadata thanh toán an toàn.
4. **Endpoint lịch sử mua hàng riêng tư (`/api/orders/my-orders`):** Cấp quyền cho vai trò `Customer` truy cập lịch sử mua hàng của chính mình thông qua giải mã JWT Token tự động (`ClaimTypes.NameIdentifier`).
5. **Cơ chế tự động nâng cấp Cơ sở dữ liệu (Auto-patching DB):** Hệ thống tự động kiểm tra cấu trúc database tại thời điểm khởi chạy. Nếu phát hiện bảng cũ hoặc database rỗng, hệ thống sẽ tự động chạy các câu lệnh DDL để cập nhật cấu trúc mới nhất và nạp dữ liệu Admin mặc định.

---

## 🚀 Hướng dẫn cài đặt và Chạy dự án

Thực hiện theo các bước đơn giản sau để chạy dự án trên máy của thầy/cô:

### 1. Cấu hình Cơ sở dữ liệu (MySQL)
* Đảm bảo **MySQL Server** đã được khởi chạy trên máy của thầy/cô.
* Tạo mới một cơ sở dữ liệu tên là `fastfooddb` (hoặc bất kỳ tên nào thầy cô muốn):
  ```sql
  CREATE DATABASE fastfooddb;
  ```
* **(Tùy chọn)** Thầy/cô có thể import trực tiếp file dữ liệu mẫu [fastfooddb.sql](file:///c:/Users/DUC%20ANH/Downloads/FastFoodHubAPI/fastfooddb.sql) ở thư mục gốc của dự án để nạp danh sách các món ăn mẫu.

### 2. Cấu hình Connection String
* Mở file cấu hình [appsettings.json](file:///c:/Users/DUC%20ANH/Downloads/FastFoodHubAPI/FastFoodHubAPI/appsettings.json) trong thư mục `FastFoodHubAPI`.
* Thay đổi tài khoản (`user`) và mật khẩu (`password`) kết nối MySQL của thầy/cô tại dòng 10:
  ```json
  "ConnectionStrings": {
    "DefaultConnection": "server=localhost;port=3306;database=fastfooddb;user=YOUR_MYSQL_USER;password=YOUR_MYSQL_PASSWORD"
  }
  ```

### 3. Khởi chạy dự án
* Mở dự án bằng Visual Studio và nhấn **F5** (dự án được cấu hình tự động mở trực tiếp trang chủ Frontend và chạy song song Backend xử lý API).
* Hoặc chạy trực tiếp qua giao diện dòng lệnh (CLI):
  ```powershell
  dotnet run --project FastFoodHubAPI/FastFoodHubAPI.csproj
  ```

---

## 🔐 Tài khoản Đăng nhập Hệ thống

Để thuận tiện cho việc chấm điểm, hệ thống đã được tự động nạp sẵn (seed) các tài khoản mặc định sau:

### 1. Tài khoản Quản trị viên (Admin)
* **Tên đăng nhập (Username):** `admin`
* **Mật khẩu (Password):** `123456`
* *Quyền hạn:* Truy cập dashboard quản trị viên, cập nhật trạng thái đơn hàng, xem báo cáo doanh thu, xuất file báo cáo.

### 2. Tài khoản Khách hàng (Customer)
* **Tên đăng nhập (Username):** `long99` hoặc `longka` (đây là các tài khoản khách hàng mẫu đã được xác thực sẵn `IsVerified = 1` và kích hoạt hoạt động trong dữ liệu mẫu `fastfooddb.sql`).
* **Mật khẩu (Password):** `123456`
* *Quyền hạn:* Đặt món ăn, xem hóa đơn, xem lịch sử mua hàng cá nhân.
* *Lưu ý về đăng ký mới:* Dự án có cấu hình sẵn SMTP để gửi email OTP thực tế. Thầy/cô có thể đăng ký tài khoản mới trực tiếp trên giao diện bằng email thật của mình và nhận mã xác thực (yêu cầu máy có kết nối Internet). Tuy nhiên, khuyến khích sử dụng các tài khoản có sẵn `long99` hoặc `longka` để bỏ qua bước xác thực email và chấm điểm nhanh nhất.

---

## 🧪 Kiểm thử đơn vị (Unit Tests)
Hệ thống đi kèm bộ kiểm thử tự động để đảm bảo tính ổn định của API bảo mật và phân quyền:
```powershell
dotnet test FastFoodHubAPI.Tests/FastFoodHubAPI.Tests.csproj
```
