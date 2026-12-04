USE shoeshop_db;
ALTER TABLE returns ADD COLUMN IF NOT EXISTS variant_id BIGINT NULL;
ALTER TABLE returns ADD COLUMN IF NOT EXISTS restocked BOOLEAN NOT NULL DEFAULT FALSE;
ALTER TABLE returns ADD COLUMN IF NOT EXISTS refund_amount DECIMAL(18,0) NOT NULL DEFAULT 0;
ALTER TABLE warranties ADD COLUMN IF NOT EXISTS variant_id BIGINT NULL;
CREATE INDEX IF NOT EXISTS idx_return_variant ON returns(order_id,product_id,variant_id);
CREATE INDEX IF NOT EXISTS idx_warranty_variant ON warranties(order_id,product_id,variant_id);
CREATE TABLE IF NOT EXISTS product_images(
 id CHAR(32) PRIMARY KEY, mime VARCHAR(20) NOT NULL, content MEDIUMBLOB NOT NULL,
 created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
) ENGINE=InnoDB;
START TRANSACTION;
INSERT IGNORE INTO suppliers(code,name,phone,email,address,note) VALUES
 ('NCC-MAU-01','Nhà cung cấp Stride mẫu','0900000101','stride@example.com','Hà Nội','Dữ liệu minh họa'),
 ('NCC-MAU-02','Nhà cung cấp PeakRun mẫu','0900000102','peakrun@example.com','Hưng Yên','Dữ liệu minh họa');
INSERT IGNORE INTO products(code,name,brand_id,category_id,price,stock,active,description,image)
 SELECT 'SG-SKU-01','Stride City Low',b.id,c.id,950000,12,1,'Sneaker mẫu nhiều kích cỡ và màu sắc.','/assets/images/shopgiay-sneaker.svg'
 FROM brands b CROSS JOIN categories c WHERE b.name='Stride' AND c.name='Sneaker';
SET @new_sample=ROW_COUNT();
INSERT INTO product_variants(product_id,sku,size,color,stock,active)
 SELECT p.id,s.sku,s.size,s.color,s.stock,1 FROM products p CROSS JOIN (
 SELECT 'SG-SKU-01-39-BLK' sku,'39' size,'Đen' color,3 stock
 UNION ALL SELECT 'SG-SKU-01-40-BLK','40','Đen',4
 UNION ALL SELECT 'SG-SKU-01-41-BLK','41','Đen',3
 UNION ALL SELECT 'SG-SKU-01-40-WHT','40','Trắng',2
 ) s WHERE p.code='SG-SKU-01' AND @new_sample=1;
COMMIT;
