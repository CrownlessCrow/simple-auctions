-- Testdata för simple_auctions (påhittade användare, inga riktiga uppgifter)
-- Kör som administratör (t.ex. root) i DBeaver med Alt+X (Execute script).
-- Skriptet kan köras om: det rensar först bara de id-intervall som det själv skapar.
-- Alla tider är relativa till körningstillfället och lagras i UTC.

USE simple_auctions;

-- OBS: raderar användare och auktioner med id 1-10, bud 1-21 och allt som hör till dem
-- (bud på auktion 1-10, bud och auktioner från användare 1-10), även sådant du skapat själv.
-- ---------- Rensa tidigare testdata (endast våra id-intervall) ----------
DELETE FROM bids     WHERE id BETWEEN 1 AND 21
                        OR auction_id BETWEEN 1 AND 10
                        OR buyer_id BETWEEN 1 AND 10
                        OR auction_id IN (SELECT id FROM auctions WHERE seller_id BETWEEN 1 AND 10);
DELETE FROM auctions WHERE id BETWEEN 1 AND 10
                        OR seller_id BETWEEN 1 AND 10;
DELETE FROM users    WHERE id BETWEEN 1 AND 10;

-- ---------- Användare (10 st) ----------
-- OBS: password_hash är en platshållare, inte en riktig hash. Dessa användare
-- kan inte logga in. Registrera de användare du vill logga in med via POST /api/users.
INSERT INTO users (id, email, password_hash) VALUES
(1, 'seed01@example.test', 'SEED-NOT-A-REAL-HASH'),
(2, 'seed02@example.test', 'SEED-NOT-A-REAL-HASH'),
(3, 'seed03@example.test', 'SEED-NOT-A-REAL-HASH'),
(4, 'seed04@example.test', 'SEED-NOT-A-REAL-HASH'),
(5, 'seed05@example.test', 'SEED-NOT-A-REAL-HASH'),
(6, 'seed06@example.test', 'SEED-NOT-A-REAL-HASH'),
(7, 'seed07@example.test', 'SEED-NOT-A-REAL-HASH'),
(8, 'seed08@example.test', 'SEED-NOT-A-REAL-HASH'),
(9, 'seed09@example.test', 'SEED-NOT-A-REAL-HASH'),
(10,'seed10@example.test', 'SEED-NOT-A-REAL-HASH');

-- ---------- Auktioner (10 st) ----------
-- Musikinstrument och musiktillbehör. 1-5 pågående och 6-10 avslutade.
-- Id, sluttider och säljare är desamma som tidigare, bara namnen är nya.
INSERT INTO auctions (id, name, end_time, seller_id) VALUES
(1, 'Akustisk gitarr, nybörjarmodell', DATE_ADD(UTC_TIMESTAMP(), INTERVAL 2 DAY),   1),
(2, 'Digitalpiano, 88 tangenter',      DATE_ADD(UTC_TIMESTAMP(), INTERVAL 5 DAY),   2),
(3, 'Cajón i björk',                   DATE_ADD(UTC_TIMESTAMP(), INTERVAL 1 DAY),   3),
(4, 'Gitarrstativ med kapodaster',     DATE_ADD(UTC_TIMESTAMP(), INTERVAL 10 DAY),  4),
(5, 'Gitarrförstärkare 30 W',          DATE_ADD(UTC_TIMESTAMP(), INTERVAL 3 HOUR),  5),
(6, 'Elbas, fyrsträngad',              DATE_SUB(UTC_TIMESTAMP(), INTERVAL 12 HOUR), 6),
(7, 'Blockflöjt i trä',                DATE_SUB(UTC_TIMESTAMP(), INTERVAL 12 HOUR), 7),
(8, 'Notställ, hopfällbart',           DATE_SUB(UTC_TIMESTAMP(), INTERVAL 4 HOUR),  8),
(9, 'Vintage synthesizer',             DATE_SUB(UTC_TIMESTAMP(), INTERVAL 12 HOUR), 9),
(10, 'Dynamisk sångmikrofon',          DATE_SUB(UTC_TIMESTAMP(), INTERVAL 2 HOUR),  10);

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
