-- table Quotes on Quotes
CREATE TABLE "Quotes" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Quotes" PRIMARY KEY AUTOINCREMENT,
    "BusinessName" TEXT NOT NULL,
    "BusinessType" TEXT NOT NULL,
    "InsuredValue" INTEGER NOT NULL,
    "StartDate" TEXT NOT NULL,
    "TermEndDate" TEXT NOT NULL,
    "BasePremium" INTEGER NOT NULL,
    "LargeValueLoading" INTEGER NOT NULL,
    "MinimumAdjustment" INTEGER NOT NULL,
    "AnnualPremium" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "CreatedOn" TEXT NOT NULL,
    "ValidUntil" TEXT NOT NULL
);

-- trigger Quotes_NoUpdate on Quotes
CREATE TRIGGER Quotes_NoUpdate BEFORE UPDATE ON Quotes BEGIN SELECT RAISE(ABORT, 'Quotes are immutable'); END;

-- table __EFMigrationsHistory on __EFMigrationsHistory
CREATE TABLE "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

-- table __EFMigrationsLock on __EFMigrationsLock
CREATE TABLE "__EFMigrationsLock" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK___EFMigrationsLock" PRIMARY KEY,
    "Timestamp" TEXT NOT NULL
);

