# JMeter — ShopGiay

Hai plan kế thừa đã đổi tên: `testing/jmeter/shopgiay-static.jmx` (8 request mỗi vòng) và `testing/jmeter/shopgiay-performance.jmx` (nhóm tài nguyên tĩnh). Chúng chỉ đo HTTP HTML/CSS/JS/hình ảnh, không thực thi JavaScript hoặc nghiệp vụ trên localStorage. Chưa nghiệm thu trên ShopGiay.

Chạy web trước, sau đó ví dụ:

```powershell
jmeter -n -t testing/jmeter/shopgiay-static.jmx -Jhost=127.0.0.1 -Jport=5517 -Jusers=10 -Jloops=5 -Jramp=10 -l results.jtl -e -o jmeter-report
```

Dùng tệp JTL và thư mục báo cáo mới/rỗng cho mỗi lần chạy. Ghi cấu hình, Error %, p95, Throughput và điều kiện đạt theo yêu cầu. Sau khi có ASP.NET Core Web API và MySQL, xây dựng riêng plan kiểm thử chức năng API và plan hiệu năng nghiệp vụ.
