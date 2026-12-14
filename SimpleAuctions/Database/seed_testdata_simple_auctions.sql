-- Testdata för simple_auctions (påhittade användare, inga riktiga uppgifter)
-- Kör som administratör (t.ex. root) i DBeaver med Alt+X (Execute script).
-- Skriptet kan köras om: det rensar först bara de id-intervall som det själv skapar.
-- Alla tider är relativa till körningstillfället och lagras i UTC.

USE simple_auctions;

-- OBS: raderar användare och auktioner med id 1-10 och bud 1-21, även sådana du skapat själv.
-- ---------- Rensa tidigare testdata (endast våra id-intervall) ----------
DELETE FROM bids     WHERE id BETWEEN 1 AND 21;
DELETE FROM auctions WHERE id BETWEEN 1 AND 10;
DELETE FROM users    WHERE id BETWEEN 1 AND 10;

-- ---------- Användare (10 st) ----------
-- OBS: password_hash är en platshållare, inte en riktig hash. Dessa användare
-- kan inte logga in. Registrera de användare du vill logga in med via POST /api/users.
INSERT INTO users (id, email, password_hash) VALUES
(1, 'user01@example.test', 'SEED-NOT-A-REAL-HASH'),
(2, 'user02@example.test', 'SEED-NOT-A-REAL-HASH'),
(3, 'user03@example.test', 'SEED-NOT-A-REAL-HASH'),
(4, 'user04@example.test', 'SEED-NOT-A-REAL-HASH'),
(5, 'user05@example.test', 'SEED-NOT-A-REAL-HASH'),
(6, 'user06@example.test', 'SEED-NOT-A-REAL-HASH'),
(7, 'user07@example.test', 'SEED-NOT-A-REAL-HASH'),
(8, 'user08@example.test', 'SEED-NOT-A-REAL-HASH'),
(9, 'user09@example.test', 'SEED-NOT-A-REAL-HASH'),
(10,'user10@example.test', 'SEED-NOT-A-REAL-HASH');

-- ---------- Auktioner (10 st) ----------
-- 1-5 pågående och 6-10 avslutade
INSERT INTO auctions (id, name, end_time, seller_id) VALUES
(1, 'Vintage synthesizer',    DATE_ADD(UTC_TIMESTAMP(), INTERVAL 2 DAY),   1),
(2, 'Cykel, 3 växlar',        DATE_ADD(UTC_TIMESTAMP(), INTERVAL 5 DAY),   2),
(3, 'Bokhylla i ek',          DATE_ADD(UTC_TIMESTAMP(), INTERVAL 1 DAY),   3),
(4, 'Kaffekvarn',             DATE_ADD(UTC_TIMESTAMP(), INTERVAL 10 DAY),  4),
(5, 'Gitarrförstärkare',      DATE_ADD(UTC_TIMESTAMP(), INTERVAL 3 HOUR),  5),
(6, 'Skrivbord',              DATE_SUB(UTC_TIMESTAMP(), INTERVAL 12 HOUR), 6),
(7, 'Retrokonsol',            DATE_SUB(UTC_TIMESTAMP(), INTERVAL 12 HOUR), 7),
(8, 'Trädgårdsstol',          DATE_SUB(UTC_TIMESTAMP(), INTERVAL 4 HOUR),  8),
(9, 'Kamera med objektiv',    DATE_SUB(UTC_TIMESTAMP(), INTERVAL 12 HOUR), 9),
(10, 'Lampa från 60-talet',   DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 HOUR),  10);

-- ---------- Bud ----------
-- Gränsfall som finns med:
--   Auktion 3: inga bud
--   Auktion 4 och 8: ett enda bud
--   Auktion 10 (avslutad): två lika höga bud (olika tid)
--   Auktion 5: slutar om 3 timmar, bra för tidsgränser
-- Budtiderna ligger alltid före auktionens sluttid.
INSERT INTO bids (id, amount, `time`, buyer_id, auction_id) VALUES
-- Bud på pågående auktioner
(1, 100.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 20 HOUR), 10, 1),
(2, 120.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 12 HOUR), 2, 1),
(3, 150.50, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 3 HOUR),  3, 1),
(4, 250.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),   3, 2),
(5, 275.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 DAY),   4, 2),
(6, 80.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 5 HOUR),  5, 4),
(7, 300.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 10 HOUR), 6, 5),
(8, 310.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 6 HOUR),  7, 5),
(9, 325.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 HOUR),  6, 5),
-- Bud på avslutade auktioner
(10, 500.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),   8, 6),
(11, 550.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 DAY),   9, 6),
(12, 45.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 4 DAY),   1, 7),
(13, 50.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 3 DAY),   1, 7),
(14, 55.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),   2, 7),
(15, 60.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 DAY),   3, 7),
(16, 30.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 8 HOUR),  4, 8),
(17, 1200.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 3 DAY),  5, 9),
(18, 1250.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 DAY),  6, 9),
(19, 1300.00, DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 DAY),  7, 9),
(20, 99.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 6 HOUR),  8, 10),
(21, 99.00,  DATE_SUB(UTC_TIMESTAMP(), INTERVAL 4 HOUR),  9, 10);

-- Kontroll
SELECT (SELECT COUNT(*) FROM users    WHERE id BETWEEN 1 AND 10) AS users,
       (SELECT COUNT(*) FROM auctions WHERE id BETWEEN 1 AND 10) AS auctions,
       (SELECT COUNT(*) FROM bids     WHERE id BETWEEN 1 AND 21) AS bids;
