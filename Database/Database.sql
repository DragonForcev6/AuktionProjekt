



SET NAMES utf8mb4;

CREATE DATABASE IF NOT EXISTS auktioner
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE auktioner;

-- 1. ANVÄNDARE
CREATE TABLE IF NOT EXISTS `Användare` (
    id INT AUTO_INCREMENT PRIMARY KEY,
    email VARCHAR(254) NOT NULL UNIQUE,
    password_hash VARCHAR(512) NOT NULL,
    username VARCHAR(50) UNIQUE,
    is_admin BOOLEAN NOT NULL DEFAULT FALSE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


-- 2. AUKTIONER
CREATE TABLE IF NOT EXISTS `Auktioner` (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    end_time DATETIME(6) NOT NULL,
    seller_id INT NOT NULL,
    start_price DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    current_price DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    bid_count INT NOT NULL DEFAULT 0,
    description TEXT,

    CONSTRAINT fk_auktioner_seller
        FOREIGN KEY (seller_id) REFERENCES `Användare`(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Update the existing auction price column
ALTER TABLE `Auktioner`
    MODIFY COLUMN start_price DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    MODIFY COLUMN current_price DECIMAL(12,2) NOT NULL DEFAULT 0.00;

-- 3. BUD
CREATE TABLE IF NOT EXISTS `Bud` (
    id INT AUTO_INCREMENT PRIMARY KEY,
    amount DECIMAL(12,2) NOT NULL,
    time DATETIME(6) NOT NULL,
    buyer_id INT NOT NULL,
    auction_id INT NOT NULL,

    CONSTRAINT fk_bud_buyer
        FOREIGN KEY (buyer_id) REFERENCES `Användare`(id),

    CONSTRAINT fk_bud_auktion
        FOREIGN KEY (auction_id) REFERENCES `Auktioner`(id),

    INDEX idx_auction_amount (auction_id, amount)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


-- 4. KÖKSREDSKAP
CREATE TABLE IF NOT EXISTS `Köksredskap` (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Namn VARCHAR(100) NOT NULL,
    Pris DECIMAL(12,2) NOT NULL,
    Beskrivning VARCHAR(255),
    CONSTRAINT uq_koksredskap_namn UNIQUE (Namn)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
