-- OBS: raderar hela databasen simple_auctions och skapar den på nytt med testdata.
-- Kör med mysql-klienten från denna mapp:
--   mysql --default-character-set=utf8mb4 -u root -p -e "source reset.sql"
DROP DATABASE IF EXISTS simple_auctions;
SOURCE init.sql;
SOURCE seed_testdata_simple_auctions.sql;
