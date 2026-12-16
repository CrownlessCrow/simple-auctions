CREATE DATABASE IF NOT EXISTS simple_auctions CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE simple_auctions;

CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    email VARCHAR(254) NOT NULL UNIQUE,
    password_hash VARCHAR(512) NOT NULL,
    is_admin TINYINT(1) NOT NULL DEFAULT 0
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS auctions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    end_time DATETIME(6) NOT NULL COMMENT 'UTC',
    start_time DATETIME(6) NULL COMMENT 'UTC, NULL = startar direkt',
    seller_id INT NOT NULL,
    cancelled tinyint(1) NOT NULL DEFAULT 0,
    start_price DECIMAL(12,2) NOT NULL DEFAULT 0,
    description VARCHAR(1000) NULL,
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

-- ---------- Användare ----------
-- ID 1 = testanvändaren som Postman loggar in med (ersätt hashen med en riktig hash från lokal DB)
INSERT INTO users (id, email, password_hash) VALUES
(1, 'luffy@onepiece.test', 'AQAAAAIAAYagAAAAEKI4S1ribLhvZ2qi3b0gf5syqSZNgG66bjykorsAjy9TGXkL4B18lO8M2jOfu+h4Eg=='),
(101, 'user01@example.test', 'SEED-NOT-A-REAL-HASH'),
(102, 'user02@example.test', 'SEED-NOT-A-REAL-HASH'),
(103, 'user03@example.test', 'SEED-NOT-A-REAL-HASH'),
(104, 'user04@example.test', 'SEED-NOT-A-REAL-HASH'),
(105, 'user05@example.test', 'SEED-NOT-A-REAL-HASH'),
(106, 'user06@example.test', 'SEED-NOT-A-REAL-HASH'),
(107, 'user07@example.test', 'SEED-NOT-A-REAL-HASH'),
(108, 'user08@example.test', 'SEED-NOT-A-REAL-HASH'),
(109, 'user09@example.test', 'SEED-NOT-A-REAL-HASH'),
(110, 'user10@example.test', 'SEED-NOT-A-REAL-HASH'),
(111, 'user11@example.test', 'SEED-NOT-A-REAL-HASH'),
(112, 'user12@example.test', 'SEED-NOT-A-REAL-HASH'),
(113, 'user13@example.test', 'SEED-NOT-A-REAL-HASH'),
(114, 'user14@example.test', 'SEED-NOT-A-REAL-HASH'),
(115, 'user15@example.test', 'SEED-NOT-A-REAL-HASH'),
(116, 'user16@example.test', 'SEED-NOT-A-REAL-HASH'),
(117, 'user17@example.test', 'SEED-NOT-A-REAL-HASH'),
(118, 'user18@example.test', 'SEED-NOT-A-REAL-HASH'),
(119, 'user19@example.test', 'SEED-NOT-A-REAL-HASH'),
(120, 'user20@example.test', 'SEED-NOT-A-REAL-HASH');
INSERT INTO users (id, email, password_hash, is_admin) VALUES
(2, 'admin@onepiece.test', 'AQAAAAIAAYagAAAAEKI4S1ribLhvZ2qi3b0gf5syqSZNgG66bjykorsAjy9TGXkL4B18lO8M2jOfu+h4Eg==', 1);

-- ---------- Auktioner ----------
-- 1 och 101-110 pågående (UTC), 111-115 avslutade (UTC)
INSERT INTO auctions (id, name, end_time, seller_id) VALUES
(1,   'Ukulele, sopran',        DATE_ADD(UTC_TIMESTAMP(), INTERVAL 7 DAY),   1),
(101, 'Akustisk gitarr, nybörjarmodell', DATE_ADD(UTC_TIMESTAMP(), INTERVAL 2 DAY),   101),
(102, 'Digitalpiano, 88 tangenter', DATE_ADD(UTC_TIMESTAMP(), INTERVAL 5 DAY),   102),
(103, 'Cajón i björk',          DATE_ADD(UTC_TIMESTAMP(), INTERVAL 1 DAY),   103),
(104, 'Gitarrstativ med kapodaster', DATE_ADD(UTC_TIMESTAMP(), INTERVAL 10 DAY),  104),
(105, 'Gitarrförstärkare 30 W', DATE_ADD(UTC_TIMESTAMP(), INTERVAL 3 HOUR),  105),
(106, 'Elbas, fyrsträngad',     DATE_ADD(UTC_TIMESTAMP(), INTERVAL 7 DAY),   106),
(107, 'Blockflöjt i trä',       DATE_ADD(UTC_TIMESTAMP(), INTERVAL 14 DAY),  107),
(108, 'Notställ, hopfällbart',  DATE_ADD(UTC_TIMESTAMP(), INTERVAL 20 DAY),  108),
(109, 'Vintage synthesizer',    DATE_ADD(UTC_TIMESTAMP(), INTERVAL 30 DAY),  109),
(110, 'Dynamisk sångmikrofon',  DATE_ADD(UTC_TIMESTAMP(), INTERVAL 4 DAY),   110),
(111, 'Gitarrsträngar, 5-pack', DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 DAY),   111),
(112, 'Trumstockar, ett par',   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 3 DAY),   112),
(113, 'Plektrum, sortiment',    DATE_SUB(UTC_TIMESTAMP(), INTERVAL 7 DAY),   113),
(114, 'Metronom',               DATE_SUB(UTC_TIMESTAMP(), INTERVAL 10 DAY),  114),
(115, 'Tvärflöjt, silverpläterad', DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),   115);

-- ---------- Bud ----------
INSERT INTO bids (id, amount, `time`, buyer_id, auction_id) VALUES
(1001, 100.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 20 HOUR),  111, 101),
(1002, 120.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 12 HOUR),  112, 101),
(1003, 150.50,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 3 HOUR),   113, 101),
(1004, 250.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),    103, 102),
(1005, 275.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 DAY),    104, 102),
(1006, 80.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 5 HOUR),   105, 104),
(1007, 300.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 10 HOUR),  106, 105),
(1008, 310.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 6 HOUR),   107, 105),
(1009, 325.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 HOUR),   106, 105),
(1010, 500.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),    108, 106),
(1011, 550.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 DAY),    109, 106),
(1012, 45.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 4 DAY),    110, 107),
(1013, 50.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 3 DAY),    111, 107),
(1014, 55.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),    112, 107),
(1015, 60.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 DAY),    113, 107),
(1016, 30.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 8 HOUR),   114, 108),
(1017, 1200.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 3 DAY),    115, 109),
(1018, 1250.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),    116, 109),
(1019, 1300.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 DAY),    117, 109),
(1020, 99.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 6 HOUR),   118, 110),
(1021, 99.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 4 HOUR),   119, 110),
(1022, 40.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 3 DAY),    112, 111),
(1023, 55.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),    113, 111),
(1024, 70.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 30 HOUR),  112, 111),
(1025, 20.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 5 DAY),    114, 112),
(1026, 25.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 4 DAY),    115, 112),
(1027, 15.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 10 DAY),   116, 113),
(1028, 18.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 9 DAY),    117, 113),
(1029, 22.50,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 8 DAY),    118, 113),
(1030, 30.00,   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 170 HOUR), 117, 113),
(1031, 750.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 4 DAY),    120, 115);