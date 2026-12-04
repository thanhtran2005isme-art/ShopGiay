# Kế hoạch kiểm thử ShopGiay

Đối tượng: website khách hàng và 14 phân hệ quản trị. Katalon Studio kiểm thử chức năng giao diện theo nhóm nghiệp vụ; Apache JMeter kiểm thử chức năng API và hiệu năng sau khi tích hợp C# / MySQL. Thiết kế test mới theo đặc tả ShopGiay, không tái sử dụng kết quả AUREL. Lưu project test, test case và báo cáo ngoài webroot phục vụ bởi Node.

- UI: đăng nhập, sản phẩm, danh mục, kho, nhập hàng, đơn hàng, khách hàng, nhà cung cấp, thanh toán, giao hàng, bảo hành, đổi trả, tài khoản, thống kê và luồng mua hàng.
- API: HTTP method, status, nội dung JSON, validation, xác thực, phân quyền, tích hợp, toàn vẹn dữ liệu, xử lý lỗi.
- Hiệu năng: tải, quá tải, đột biến, kéo dài; Response Time, p95, Throughput, Error Rate theo tiêu chí đã thống nhất.

Không có số test case hay ngưỡng đạt cố định khi chưa xác định yêu cầu. Kết quả thực tế ghi tại TEST-SUMMARY.md, báo cáo riêng theo công cụ.
