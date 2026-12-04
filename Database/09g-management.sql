USE shoeshop_db;
CREATE TABLE IF NOT EXISTS store_settings(
 id INT PRIMARY KEY CHECK(id=1),store_name VARCHAR(80) NOT NULL,tagline VARCHAR(150) NOT NULL,
 announcement VARCHAR(200) NOT NULL DEFAULT '',hotline VARCHAR(20) NOT NULL DEFAULT '',email VARCHAR(150) NOT NULL DEFAULT '',
 address VARCHAR(300) NOT NULL DEFAULT '',banner_enabled BOOLEAN NOT NULL DEFAULT TRUE,
 banner_title VARCHAR(120) NOT NULL,banner_description VARCHAR(500) NOT NULL,banner_image VARCHAR(2048) NOT NULL DEFAULT '',
 banner_button VARCHAR(50) NOT NULL,banner_link VARCHAR(100) NOT NULL,
 updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),updated_by BIGINT NULL,FOREIGN KEY(updated_by) REFERENCES users(id)
) ENGINE=InnoDB;
INSERT IGNORE INTO store_settings(id,store_name,tagline,announcement,banner_title,banner_description,banner_button,banner_link)
VALUES(1,'SHOPGIAY','Tự tin trên từng bước chân','SHOPGIAY · Tự tin trên từng bước chân','Bước đi tự tin. Chất riêng mỗi ngày.','Từ sneaker năng động đến giày công sở tinh tế. Chọn đôi giày phù hợp với nhịp sống và phong cách của bạn.','Khám phá bộ sưu tập','home.html#san-pham');
CREATE TABLE IF NOT EXISTS operating_expenses(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,expense_date DATE NOT NULL,category VARCHAR(30) NOT NULL,
 amount DECIMAL(15,0) NOT NULL CHECK(amount>0),description VARCHAR(300) NOT NULL,
 created_by BIGINT NOT NULL,created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
 voided_at DATETIME(6) NULL,voided_by BIGINT NULL,FOREIGN KEY(created_by) REFERENCES users(id),FOREIGN KEY(voided_by) REFERENCES users(id),
 INDEX(expense_date,voided_at)
) ENGINE=InnoDB;
ALTER TABLE order_items ADD COLUMN IF NOT EXISTS unit_cost DECIMAL(15,0) NULL;
ALTER TABLE order_item_variants ADD COLUMN IF NOT EXISTS unit_cost DECIMAL(15,0) NULL;
CREATE INDEX IF NOT EXISTS idx_receipt_cost ON receipts(product_id,variant_id,status,updated_at,id);
