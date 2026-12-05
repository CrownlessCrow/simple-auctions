CREATE TABLE IF NOT EXISTS Users (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(100) NOT NULL UNIQUE,
    Email VARCHAR(255) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Auctions (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Title VARCHAR(255) NOT NULL,
    Description TEXT NULL,
    StartPrice DECIMAL(10, 2) NOT NULL DEFAULT 0.00,
    SellerId INT NOT NULL,
    EndTime DATETIME NOT NULL,
    CONSTRAINT fk_auctions_seller FOREIGN KEY (SellerId) REFERENCES Users(Id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Bids (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    AuctionId INT NOT NULL,
    BidderId INT NOT NULL,
    Amount DECIMAL(10, 2) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_bids_auction FOREIGN KEY (AuctionId) REFERENCES Auctions(Id),
    CONSTRAINT fk_bids_bidder FOREIGN KEY (BidderId) REFERENCES Users(Id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Testanvändare (OBS: uppdatera PasswordHash om ert API använder t.ex. BCrypt eller SHA256)
INSERT INTO Users (Id, Username, Email, PasswordHash) VALUES
    (1, 'luffy', 'luffy@onepiece.test', 'testpassword'),
    (2, 'zoro', 'zoro@onepiece.test', 'testpassword');

-- Startauktioner som Postman-testerna pekar på (1 = aktiv, 106 = har redan bud, 111 = avslutad)
INSERT INTO Auctions (Id, Title, Description, StartPrice, SellerId, EndTime) VALUES
    (1, 'Straw Hat', 'Klassisk stråhatt i nyskick', 100.00, 1, DATE_ADD(NOW(), INTERVAL 7 DAY)),
    (106, 'Wado Ichimonji', 'Sällsynt svärd med pågående budgivning', 500.00, 1, DATE_ADD(NOW(), INTERVAL 7 DAY)),
    (111, 'Log Pose', 'Avslutad auktion för test av utgången tid', 50.00, 1, DATE_SUB(NOW(), INTERVAL 1 DAY));

-- Befintligt bud på auktion 106
INSERT INTO Bids (Id, AuctionId, BidderId, Amount) VALUES
    (1, 106, 2, 550.00);