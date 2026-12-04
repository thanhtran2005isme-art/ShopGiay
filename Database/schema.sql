CREATE DATABASE IF NOT EXISTS shoeshop_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE shoeshop_db;
CREATE TABLE IF NOT EXISTS users (
 id BIGINT PRIMARY KEY AUTO_INCREMENT, username VARCHAR(150) NOT NULL UNIQUE, name VARCHAR(100) NOT NULL,
 password_hash VARCHAR(512) NOT NULL, role ENUM('admin','staff','customer') NOT NULL, active BOOLEAN NOT NULL DEFAULT TRUE,
 token_version INT NOT NULL DEFAULT 0, created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS brands(id BIGINT PRIMARY KEY AUTO_INCREMENT,name VARCHAR(50) NOT NULL UNIQUE) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS categories(id BIGINT PRIMARY KEY AUTO_INCREMENT,name VARCHAR(50) NOT NULL UNIQUE) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS products(
 id BIGINT PRIMARY KEY AUTO_INCREMENT, code VARCHAR(30) NOT NULL UNIQUE,name VARCHAR(100) NOT NULL,
 brand_id BIGINT NOT NULL,category_id BIGINT NOT NULL,price DECIMAL(15,0) NOT NULL,stock INT NOT NULL DEFAULT 0,
 active BOOLEAN NOT NULL DEFAULT TRUE,description VARCHAR(1000) NOT NULL DEFAULT '',image VARCHAR(2048) NOT NULL DEFAULT '',
 CONSTRAINT fk_product_brand FOREIGN KEY(brand_id) REFERENCES brands(id),
 CONSTRAINT fk_product_category FOREIGN KEY(category_id) REFERENCES categories(id),
 CONSTRAINT ck_price CHECK(price>0),CONSTRAINT ck_stock CHECK(stock>=0),
 INDEX idx_product_active_category(active,category_id)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS customers(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,user_id BIGINT NULL UNIQUE,name VARCHAR(100) NOT NULL,phone VARCHAR(10) NOT NULL,
 email VARCHAR(150) NOT NULL DEFAULT '',address VARCHAR(300) NOT NULL DEFAULT '',
 CONSTRAINT fk_customer_user FOREIGN KEY(user_id) REFERENCES users(id)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS orders(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,code VARCHAR(40) NOT NULL UNIQUE,customer_id BIGINT NOT NULL,created_by BIGINT NOT NULL,
 status ENUM('draft','confirmed','cancelled') NOT NULL DEFAULT 'draft',total DECIMAL(18,0) NOT NULL,
 source ENUM('admin','storefront') NOT NULL,shipping_name VARCHAR(100) NOT NULL,shipping_phone VARCHAR(10) NOT NULL,
 shipping_email VARCHAR(150) NOT NULL DEFAULT '',shipping_address VARCHAR(300) NOT NULL DEFAULT '',note VARCHAR(500) NOT NULL DEFAULT '',
 created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),confirmed_at DATETIME(6) NULL,
 CONSTRAINT fk_order_customer FOREIGN KEY(customer_id) REFERENCES customers(id),
 CONSTRAINT fk_order_user FOREIGN KEY(created_by) REFERENCES users(id),CONSTRAINT ck_total CHECK(total>0),
 INDEX idx_order_customer(customer_id),INDEX idx_order_status_date(status,confirmed_at)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS order_items(
 order_id BIGINT NOT NULL,product_id BIGINT NOT NULL,code VARCHAR(30) NOT NULL,name VARCHAR(100) NOT NULL,
 price DECIMAL(15,0) NOT NULL,quantity INT NOT NULL,PRIMARY KEY(order_id,product_id),
 CONSTRAINT fk_item_order FOREIGN KEY(order_id) REFERENCES orders(id),
 CONSTRAINT fk_item_product FOREIGN KEY(product_id) REFERENCES products(id),
 CONSTRAINT ck_item_qty CHECK(quantity>0),CONSTRAINT ck_item_price CHECK(price>0)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS stock_movements(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,product_id BIGINT NOT NULL,user_id BIGINT NOT NULL,order_id BIGINT NULL,
 quantity INT NOT NULL,reason VARCHAR(300) NOT NULL,created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 CONSTRAINT fk_movement_product FOREIGN KEY(product_id) REFERENCES products(id),
 CONSTRAINT fk_movement_user FOREIGN KEY(user_id) REFERENCES users(id),
 CONSTRAINT fk_movement_order FOREIGN KEY(order_id) REFERENCES orders(id),
 INDEX idx_movement_product(product_id,created_at)
) ENGINE=InnoDB;
INSERT IGNORE INTO brands(name) VALUES ('Stride'),('UrbanStep'),('PeakRun'),('Forma'),('Courtline');
INSERT IGNORE INTO categories(name) VALUES ('Sneaker'),('Giày công sở'),('Giày thể thao');
INSERT IGNORE INTO products(code,name,brand_id,category_id,price,stock,active,description,image)
SELECT s.code,s.name,b.id,c.id,s.price,s.stock,s.active,s.description,s.image
FROM (
 SELECT 'ST001' code,'Stride Urban Classic' name,'Stride' brand,'Sneaker' category,1250000 price,8 stock,1 active,'Thân giày vải dệt màu kem, đế cao su êm.' description,'/assets/images/shopgiay-sneaker.svg' image
 UNION ALL SELECT 'US001','UrbanStep Oxford','UrbanStep','Giày công sở',680000,12,1,'Kiểu dáng công sở thanh lịch.','/assets/images/shopgiay-office.svg'
 UNION ALL SELECT 'PR001','PeakRun Aero Runner','PeakRun','Giày thể thao',325000,3,1,'Thân lưới thoáng khí.','/assets/images/shopgiay-sport.svg'
 UNION ALL SELECT 'FM001','Forma Canvas Low','Forma','Sneaker',790000,5,1,'Thân canvas phối màu.','/assets/images/shopgiay-sneaker.svg'
 UNION ALL SELECT 'CL001','Courtline Premium','Courtline','Sneaker',2180000,2,1,'Đế đệm êm.','/assets/images/shopgiay-sneaker.svg'
 UNION ALL SELECT 'PR002','PeakRun Everyday Lite','PeakRun','Giày thể thao',125000,20,1,'Giày nhẹ đi hằng ngày.','/assets/images/shopgiay-sport.svg'
 UNION ALL SELECT 'ST002','Stride Street High','Stride','Sneaker',890000,0,0,'Tạm ngừng kinh doanh.','/assets/images/shopgiay-sneaker.svg'
) s JOIN brands b ON b.name=s.brand JOIN categories c ON c.name=s.category;
