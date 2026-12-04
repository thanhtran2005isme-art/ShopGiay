# Retail UX — danh mục và chi tiết giày
- Bộ lọc theo danh mục, thương hiệu, khoảng giá, tìm kiếm không dấu, sắp xếp giá/tên/mới thêm, 12 sản phẩm mỗi trang. Trạng thái bộ lọc ghi trong URL để tải lại/ chia sẻ; không lưu dữ liệu nghiệp vụ vào localStorage.
- Sản phẩm có SKU hiển thị 'Xem size / màu' ở danh mục thay vì suy diễn tồn khả dụng từ tổng tồn. Chi tiết lấy SKU đang bán qua API hiện có, cộng tồn khả dụng, yêu cầu chọn SKU trước khi thêm, giới hạn số lượng và khóa thao tác trong lúc gửi.
- Giữ nguyên API/database và dữ liệu. Bộ lọc/phân trang thực hiện trong RAM trên danh mục được tải bởi API client hiện tại; với danh mục lớn cần chuyển lọc/phân trang về máy chủ. Mới thêm sắp xếp theo ID giảm dần. Không tự thay ảnh/địa chỉ/chính sách chưa được cung cấp.
- Kiểm thử: tests/e2e/catalog-retail.spec.js (chỉ đọc API và kiểm tra validation giao diện; không tạo dữ liệu).
