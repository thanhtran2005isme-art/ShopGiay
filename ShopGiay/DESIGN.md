# ShopGiay — Design System (UI refresh)

Phạm vi: storefront (trang chủ, sản phẩm, yêu thích, giỏ hàng, thanh toán, xác thực, tài khoản, đơn hàng, giới thiệu/liên hệ), quản trị (các phân hệ dùng app.js), QA, Lab và Portfolio. Giữ HTML/CSS/JavaScript thuần, không framework mới, không thay đổi luồng nghiệp vụ.

## Master
- Tham chiếu skill MCP `ui-ux-pro-max`: e-commerce vibrant/block, feature-rich showcase, sales intelligence dashboard; ưu tiên phân cấp thị giác và CTA. Dùng dữ liệu products/colors/UX/HTML-Tailwind đã đọc, triển khai tương đương bằng CSS thuần.
- Màu: ink #172822, pine #132F28, primary #17604A, CTA #A63E16, lime #D8EF7E, canvas #F5F5EF, border #DCE3D9. Cam dùng hành động mua/giá; xanh quản trị và trạng thái; lime trên nền tối.
- Font Be Vietnam Pro nội bộ, fallback Segoe UI; số tiền tabular; tiêu đề đậm, khoảng cách có cấp bậc. Radius 9–24px, bóng nhẹ. Không dùng emoji làm icon.
- Tokens trong `design-system.css` được import từ storefront.css, styles.css, lab.css và qa-portfolio.css; home.css và qa.css kế thừa.
- Tương tác: trạng thái hover ổn định, focus visible, target 44px trên mobile, reduced-motion; giữ nhãn accessible, id/data-testid và bảng cuộn trong container.

## Page overrides
- Home: hero xanh rừng với CTA lime, khối lợi ích, category chips, grid 4/3/2 cột, thẻ sản phẩm trắng và giá cam, footer tối.
- Customer flows: form rõ ràng, thẻ tổng tiền, trang chi tiết media nổi bật, empty state và bảng thống nhất.
- Admin: sidebar xanh rừng, mục active lime, topbar sáng, dashboard có KPI, bảng và modal; mobile dùng thanh menu cuộn ngang.
- QA/Lab/Portfolio: cùng token nhưng mật độ thông tin cao hơn, kết quả thực thi có trạng thái chữ, không ghi Pass giả.

## Nghiệm thu
Kiểm tra 375/768/1024/1440px, focus, ảnh offline, luồng khách và admin, QA, in phiếu. Chỉ ghi PASS sau khi thực thi thực tế. Backend C# / MySQL chưa thay đổi.
