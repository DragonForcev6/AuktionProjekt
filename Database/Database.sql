



CREATE DATABASE IF NOT EXISTS simple_auctions
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE simple_auctions;

-- 1. USERS
CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    email VARCHAR(254) NOT NULL UNIQUE,
    password_hash VARCHAR(512) NOT NULL,
    username VARCHAR(50) UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


-- 2. AUCTIONS
CREATE TABLE IF NOT EXISTS auctions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    end_time DATETIME(6) NOT NULL,
    seller_id INT NOT NULL,
    start_price DECIMAL(10,2) NOT NULL DEFAULT 0.00,
    current_price DECIMAL(10,2) NOT NULL DEFAULT 0.00,
    bid_count INT NOT NULL DEFAULT 0,
    description TEXT,

    CONSTRAINT fk_auctions_seller
        FOREIGN KEY (seller_id) REFERENCES users(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


-- 3. BIDS
CREATE TABLE IF NOT EXISTS bids (
    id INT AUTO_INCREMENT PRIMARY KEY,
    amount DECIMAL(12,2) NOT NULL,
    time DATETIME(6) NOT NULL,
    buyer_id INT NOT NULL,
    auction_id INT NOT NULL,

    CONSTRAINT fk_bids_buyer
        FOREIGN KEY (buyer_id) REFERENCES users(id),

    CONSTRAINT fk_bids_auction
        FOREIGN KEY (auction_id) REFERENCES auctions(id),

    INDEX idx_auction_amount (auction_id, amount)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


-- 4. KÖKSREDSKAP
CREATE TABLE IF NOT EXISTS `Köksredskap` (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Namn VARCHAR(100) NOT NULL,
    Pris DECIMAL(10,2) NOT NULL,
    Beskrivning VARCHAR(255)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
