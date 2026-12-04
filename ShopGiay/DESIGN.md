# ShopGiay — Design System (UI refresh)

Phạm vi: storefront (trang chủ, sản phẩm, yêu thích, giỏ hàng, thanh toán, xác thực, tài khoản, đơn hàng, giới thiệu/liên hệ), quản trị (các phân hệ dùng app.js), QA, Lab và Portfolio. Giữ HTML/CSS/JavaScript thuần, không framework mới, không thay đổi luồng nghiệp vụ.

## Master
- Tham chiếu skill MCP `ui-ux-pro-max`: e-commerce vibrant/block, feature-rich showcase, sales intelligence dashboard; ưu tiên phân cấp thị giác và CTA. Dùng dữ liệu products/colors/UX/HTML-Tailwind đã đọc, triển khai tương đương bằng CSS thuần.
- Màu: ink #192333, navy #182638, primary #244F69, CTA #A74323, canvas #F6F6F4, border #DCE2E8. Cam đất cho hành động mua hàng; navy/blue cho quản trị và điều hướng; trạng thái nghiệp vụ giữ màu ngữ nghĩa.
- Font Be Vietnam Pro nội bộ, fallback Segoe UI; số tiền tabular; tiêu đề đậm, khoảng cách có cấp bậc. Radius 9–24px, bóng nhẹ. Không dùng emoji làm icon.
- Tokens trong `design-system.css` được import từ storefront.css, styles.css, lab.css và qa-portfolio.css; home.css và qa.css kế thừa.
- Tương tác: trạng thái hover ổn định, focus visible, target 44px trên mobile, reduced-motion; giữ nhãn accessible, id/data-testid và bảng cuộn trong container.

## Page overrides
- Home: hero navy với CTA cam đất, khối lợi ích, category chips, grid 4/3/2 cột, thẻ sản phẩm trắng và giá cam, footer tối.
- Customer flows: form rõ ràng, thẻ tổng tiền, trang chi tiết media nổi bật, empty state và bảng thống nhất.
- Admin: sidebar navy, mục active nền xanh xám sáng, topbar sáng, dashboard có KPI, bảng và modal; mobile dùng thanh menu cuộn ngang.
- QA/Lab/Portfolio: cùng token nhưng mật độ thông tin cao hơn, kết quả thực thi có trạng thái chữ, không ghi Pass giả.

## Nghiệm thu
Kiểm tra 375/768/1024/1440px, focus, ảnh offline, luồng khách và admin, QA, in phiếu. Chỉ ghi PASS sau khi thực thi thực tế. Backend C# / MySQL chưa thay đổi.

CSS resilience: token có fallback ngay tại nơi sử dụng. Static server phải trả HTTP 200 và Content-Type text/css cho design-system.css. Regression test UI-TOKENS kiểm tra màu, font và chiều rộng thực tế.
