USE RoomRentalManagement;
GO

IF COL_LENGTH('dbo.HopDong', 'ChiSoDienDauKy') IS NULL
    ALTER TABLE dbo.HopDong ADD ChiSoDienDauKy DECIMAL(18,3) NOT NULL
        CONSTRAINT DF_HopDong_ChiSoDien DEFAULT 0;
GO

IF COL_LENGTH('dbo.HopDong', 'ChiSoNuocDauKy') IS NULL
    ALTER TABLE dbo.HopDong ADD ChiSoNuocDauKy DECIMAL(18,3) NOT NULL
        CONSTRAINT DF_HopDong_ChiSoNuoc DEFAULT 0;
GO

IF COL_LENGTH('dbo.HopDong', 'SoXeBanDau') IS NULL
    ALTER TABLE dbo.HopDong ADD SoXeBanDau INT NOT NULL
        CONSTRAINT DF_HopDong_SoXe DEFAULT 0;
GO
