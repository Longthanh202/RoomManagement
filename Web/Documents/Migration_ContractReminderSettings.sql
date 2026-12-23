IF OBJECT_ID(N'dbo.CauHinhNhacHopDong', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CauHinhNhacHopDong
    (
        ChuTroId BIGINT NOT NULL PRIMARY KEY,
        IsEnabled BIT NOT NULL CONSTRAINT DF_CauHinhNhacHopDong_IsEnabled DEFAULT (1),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_CauHinhNhacHopDong_UpdatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_CauHinhNhacHopDong_ChuTro
            FOREIGN KEY (ChuTroId) REFERENCES dbo.ChuTro(Id)
    );

    INSERT INTO dbo.CauHinhNhacHopDong (ChuTroId, IsEnabled)
    SELECT Id, 1
    FROM dbo.ChuTro;
END;
