-- База данных информационной системы «Аптека» (MySQL 8.0)
CREATE DATABASE IF NOT EXISTS apteka_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE apteka_db;

DROP TABLE IF EXISTS sales;
DROP TABLE IF EXISTS medicines;
DROP TABLE IF EXISTS categories;
DROP TABLE IF EXISTS users;

CREATE TABLE users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    login VARCHAR(50) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    full_name VARCHAR(120) NOT NULL,
    role ENUM('Pharmacist', 'Manager') NOT NULL DEFAULT 'Pharmacist'
);

CREATE TABLE categories (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE medicines (
    id INT AUTO_INCREMENT PRIMARY KEY,
    article VARCHAR(20) NOT NULL UNIQUE,
    trade_name VARCHAR(150) NOT NULL,
    inn_name VARCHAR(150) NOT NULL,
    category_id INT NOT NULL,
    dosage_form VARCHAR(80) NOT NULL,
    manufacturer VARCHAR(120) NOT NULL,
    price DECIMAL(10, 2) NOT NULL CHECK (price > 0),
    stock_quantity INT NOT NULL DEFAULT 0 CHECK (stock_quantity >= 0),
    requires_prescription TINYINT(1) NOT NULL DEFAULT 0,
    expiry_date DATE NOT NULL,
    FOREIGN KEY (category_id) REFERENCES categories(id) ON DELETE RESTRICT
);

CREATE TABLE sales (
    id INT AUTO_INCREMENT PRIMARY KEY,
    receipt_code VARCHAR(15) NOT NULL UNIQUE,
    medicine_id INT NOT NULL,
    user_id INT NOT NULL,
    quantity INT NOT NULL CHECK (quantity > 0),
    discount_type ENUM('None', 'LoyaltyCard', 'BenefitPrescription') NOT NULL DEFAULT 'None',
    with_bag TINYINT(1) NOT NULL DEFAULT 0,
    total_cost DECIMAL(10, 2) NOT NULL,
    prescription_number VARCHAR(50) NULL,
    status ENUM('Completed', 'Cancelled') NOT NULL DEFAULT 'Completed',
    sale_date DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (medicine_id) REFERENCES medicines(id),
    FOREIGN KEY (user_id) REFERENCES users(id)
);

INSERT INTO users (login, password_hash, full_name, role) VALUES
('pharmacist', 'pharma123', 'Беляева А.Н.', 'Pharmacist'),
('manager', 'admin123', 'Васильева А.Д.', 'Manager');

INSERT INTO categories (name) VALUES
('Обезболивающие и жаропонижающие'),
('Антибиотики'),
('Противовирусные средства'),
('Сердечно-сосудистые препараты'),
('Витамины и БАДы');

INSERT INTO medicines (article, trade_name, inn_name, category_id, dosage_form, manufacturer, price, stock_quantity, requires_prescription, expiry_date) VALUES
('MED-101', 'Нурофен Экспресс', 'Ибупрофен', 1, 'Капсулы 200 мг №20', 'Рекитт Бенкизер', 340.00, 45, 0, '2027-08-15'),
('MED-102', 'Амоксиклав', 'Амоксициллин + Клавулановая кислота', 2, 'Таблетки 875+125 мг №14', 'Сандоз', 520.00, 22, 1, '2027-05-10'),
('MED-103', 'Ингавирин', 'Имидазолилэтанамид пентандиовой кислоты', 3, 'Капсулы 90 мг №10', 'Валента Фарм', 790.00, 30, 0, '2027-11-20'),
('MED-104', 'Конкор', 'Бисопролол', 4, 'Таблетки 5 мг №30', 'Мерк', 410.00, 18, 1, '2028-01-12'),
('MED-105', 'Компливит', 'Поливитамины + Минералы', 5, 'Таблетки №60', 'Фармстандарт', 310.00, 50, 0, '2027-09-01');
