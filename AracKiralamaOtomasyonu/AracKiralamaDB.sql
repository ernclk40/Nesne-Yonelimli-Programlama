-- ============================================================================
-- C# WinForms - Kalıtım ve Veritabanı Entegrasyonlu Araç Kiralama Otomasyonu
-- Veritabanı Oluşturma Scripti (AracKiralamaDB)
-- Kullanım: SQL Server Management Studio (SSMS) üzerinde açıp F5'e basınız.
-- ============================================================================

CREATE DATABASE AracKiralamaDB;
GO

USE AracKiralamaDB;
GO

-- 1. Araçlar Tablosu
CREATE TABLE Araclar (
    AracId INT IDENTITY(1,1) PRIMARY KEY,
    Marka NVARCHAR(50) NOT NULL,
    Model NVARCHAR(50) NOT NULL,
    Renk NVARCHAR(30) NOT NULL,
    UretimYili INT NOT NULL,
    GunlukUcret DECIMAL(10,2) NOT NULL,
    KapiSayisi INT NOT NULL,
    YakitTuru NVARCHAR(30) NOT NULL,
    VitesTuru NVARCHAR(30) NOT NULL,
    Durum NVARCHAR(20) NOT NULL DEFAULT 'Müsait'
);
GO

-- 2. Kiralamalar Tablosu (Araclar tablosu ile 1-N ilişkili)
CREATE TABLE Kiralamalar (
    KiralamaId INT IDENTITY(1,1) PRIMARY KEY,
    AracId INT NOT NULL,
    MusteriAdSoyad NVARCHAR(100) NOT NULL,
    Telefon NVARCHAR(20) NULL,
    BaslangicTarihi DATETIME NOT NULL,
    GunSayisi INT NOT NULL,
    ToplamUcret DECIMAL(10,2) NOT NULL,
    TeslimDurumu NVARCHAR(20) NOT NULL DEFAULT 'Kirada',
    CONSTRAINT FK_Kiralamalar_Araclar FOREIGN KEY (AracId) REFERENCES Araclar(AracId)
);
GO
