CREATE DATABASE IF NOT EXISTS simple_auctions CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE simple_auctions;

CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    email VARCHAR(254) NOT NULL UNIQUE,
    password_hash VARCHAR(512) NOT NULL
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS auctions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    end_time DATETIME(6) NOT NULL COMMENT 'UTC',
    seller_id INT NOT NULL,
    FOREIGN KEY (seller_id) REFERENCES users(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS bids (
    id INT AUTO_INCREMENT PRIMARY KEY,
    amount DECIMAL(12,2) NOT NULL,
    time DATETIME(6) NOT NULL COMMENT 'UTC',
    buyer_id INT NOT NULL,
    auction_id INT NOT NULL,
    FOREIGN KEY (buyer_id) REFERENCES users(id),
    FOREIGN KEY (auction_id) REFERENCES auctions(id),
    INDEX auction_amount (auction_id, amount)
) ENGINE=InnoDB;

-- Testanvändare (byt ut password_hash mot hashen från er lokala databas/seed_testdata om login ger 401)
INSERT INTO users (id, email, password_hash) VALUES
    (1, 'luffy@onepiece.test', 'testpassword'),
    (2, 'zoro@onepiece.test', 'testpassword');

-- Startauktioner i UTC (1 = aktiv, 106 = aktiv med ett bud, 111 = avslutad)
INSERT INTO auctions (id, name, end_time, seller_id) VALUES
    (1, 'Straw Hat', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 7 DAY), 1),
    (106, 'Wado Ichimonji', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 7 DAY), 1),
    (111, 'Log Pose', DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 1 DAY), 1);

-- Befintligt bud på auktion 106
INSERT INTO bids (id, amount, time, buyer_id, auction_id) VALUES
    (1, 550.00, UTC_TIMESTAMP(6), 2, 106);