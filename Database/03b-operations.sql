USE shoeshop_db;
CREATE TABLE IF NOT EXISTS product_variants(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,product_id BIGINT NOT NULL,sku VARCHAR(40) NOT NULL UNIQUE,
 size VARCHAR(20) NOT NULL,color VARCHAR(50) NOT NULL,stock INT NOT NULL DEFAULT 0,active BOOLEAN NOT NULL DEFAULT TRUE,
 UNIQUE(product_id,size,color),FOREIGN KEY(product_id) REFERENCES products(id),CHECK(stock>=0)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS order_item_variants(
 order_id BIGINT NOT NULL,product_id BIGINT NOT NULL,variant_id BIGINT NOT NULL,sku VARCHAR(40) NOT NULL,
 size VARCHAR(20) NOT NULL,color VARCHAR(50) NOT NULL,quantity INT NOT NULL,
 PRIMARY KEY(order_id,variant_id),FOREIGN KEY(order_id,product_id) REFERENCES order_items(order_id,product_id),
 FOREIGN KEY(variant_id) REFERENCES product_variants(id),CHECK(quantity>0)
) ENGINE=InnoDB;
ALTER TABLE stock_movements ADD COLUMN IF NOT EXISTS variant_id BIGINT NULL;
CREATE TABLE IF NOT EXISTS suppliers(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,code VARCHAR(40) NOT NULL UNIQUE,name VARCHAR(100) NOT NULL UNIQUE,phone VARCHAR(20) NOT NULL,email VARCHAR(150) NOT NULL DEFAULT '',address VARCHAR(300) NOT NULL DEFAULT '',note VARCHAR(300) NOT NULL DEFAULT '',status ENUM('active','inactive') NOT NULL DEFAULT 'active',created_at DATETIME(6) DEFAULT CURRENT_TIMESTAMP(6),updated_at DATETIME(6) NULL
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS receipts(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,code VARCHAR(40) NOT NULL UNIQUE,supplier_id BIGINT NOT NULL,product_id BIGINT NOT NULL,variant_id BIGINT NULL,quantity INT NOT NULL,unit_cost DECIMAL(15,0) NOT NULL,amount DECIMAL(18,0) NOT NULL,status ENUM('draft','received','cancelled') NOT NULL DEFAULT 'draft',note VARCHAR(300) NOT NULL DEFAULT '',created_at DATETIME(6) DEFAULT CURRENT_TIMESTAMP(6),updated_at DATETIME(6) NULL,
 FOREIGN KEY(supplier_id) REFERENCES suppliers(id),FOREIGN KEY(product_id) REFERENCES products(id),FOREIGN KEY(variant_id) REFERENCES product_variants(id),CHECK(quantity>0),CHECK(unit_cost>0)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS payments(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,code VARCHAR(40) NOT NULL UNIQUE,order_id BIGINT NOT NULL,method ENUM('cash','transfer','cod') NOT NULL,amount DECIMAL(18,0) NOT NULL,status ENUM('pending','paid','refunded') NOT NULL DEFAULT 'pending',note VARCHAR(300) NOT NULL DEFAULT '',created_at DATETIME(6) DEFAULT CURRENT_TIMESTAMP(6),updated_at DATETIME(6) NULL,FOREIGN KEY(order_id) REFERENCES orders(id)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS deliveries(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,code VARCHAR(40) NOT NULL UNIQUE,order_id BIGINT NOT NULL UNIQUE,address VARCHAR(300) NOT NULL,carrier VARCHAR(100) NOT NULL,tracking VARCHAR(80) NOT NULL UNIQUE,status ENUM('pending','shipping','delivered','failed') NOT NULL DEFAULT 'pending',note VARCHAR(300) NOT NULL DEFAULT '',created_at DATETIME(6) DEFAULT CURRENT_TIMESTAMP(6),updated_at DATETIME(6) NULL,FOREIGN KEY(order_id) REFERENCES orders(id)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS warranties(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,code VARCHAR(40) NOT NULL UNIQUE,order_id BIGINT NOT NULL,product_id BIGINT NOT NULL,serial VARCHAR(80) NOT NULL UNIQUE,months INT NOT NULL,start_at DATETIME(6) NOT NULL,expiry DATETIME(6) NOT NULL,status ENUM('active','processing','completed','expired') NOT NULL DEFAULT 'active',note VARCHAR(300) NOT NULL DEFAULT '',created_at DATETIME(6) DEFAULT CURRENT_TIMESTAMP(6),updated_at DATETIME(6) NULL,FOREIGN KEY(order_id,product_id) REFERENCES order_items(order_id,product_id),CHECK(months BETWEEN 1 AND 60)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS returns(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,code VARCHAR(40) NOT NULL UNIQUE,order_id BIGINT NOT NULL,product_id BIGINT NOT NULL,quantity INT NOT NULL,reason VARCHAR(300) NOT NULL,amount DECIMAL(18,0) NOT NULL,status ENUM('pending','approved','rejected','completed') NOT NULL DEFAULT 'pending',note VARCHAR(300) NOT NULL DEFAULT '',created_at DATETIME(6) DEFAULT CURRENT_TIMESTAMP(6),updated_at DATETIME(6) NULL,FOREIGN KEY(order_id,product_id) REFERENCES order_items(order_id,product_id),CHECK(quantity>0)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS cart_items(
 id BIGINT PRIMARY KEY AUTO_INCREMENT,user_id BIGINT NOT NULL,product_id BIGINT NOT NULL,variant_id BIGINT NULL,variant_key BIGINT AS (IFNULL(variant_id,0)) PERSISTENT,quantity INT NOT NULL,
 UNIQUE(user_id,product_id,variant_key),FOREIGN KEY(user_id) REFERENCES users(id),FOREIGN KEY(product_id) REFERENCES products(id),FOREIGN KEY(variant_id) REFERENCES product_variants(id),CHECK(quantity>0)
) ENGINE=InnoDB;
CREATE TABLE IF NOT EXISTS wishlist(
 user_id BIGINT NOT NULL,product_id BIGINT NOT NULL,PRIMARY KEY(user_id,product_id),FOREIGN KEY(user_id) REFERENCES users(id),FOREIGN KEY(product_id) REFERENCES products(id)
) ENGINE=InnoDB;
