/*
===============================================================================
UPGRADE SCRIPT: QUAN LY DUNG THU, GOI SU DUNG, NGAN HANG BAT BUOC & WEBHOOK
DATABASE: RoomRentalManagement (Microsoft SQL Server)
QUY UOC:
- Idempotent: co the chay nhieu lan ma khong loi trung bang/cot/du lieu mau.
- Khong luu thong tin tai khoan ngan hang that hoac khoa bi mat API trong kho ma.
===============================================================================
*/

USE RoomRentalManagement;
GO

SET NOCOUNT ON;
GO

/* ============================================================================
   1. BO SUNG COT CHO BANG dbo.TaiKhoanNganHang & CHI MUC CHO dbo.ThanhToan
   ============================================================================ */

IF COL_LENGTH('dbo.TaiKhoanNganHang', 'DaXacMinh') IS NULL
BEGIN
    ALTER TABLE dbo.TaiKhoanNganHang
    ADD DaXacMinh BIT NOT NULL
        CONSTRAINT DF_TaiKhoanNganHang_DaXacMinh DEFAULT 0;
END
GO

IF COL_LENGTH('dbo.TaiKhoanNganHang', 'WebhookLienKetId') IS NULL
BEGIN
    ALTER TABLE dbo.TaiKhoanNganHang
    ADD WebhookLienKetId VARCHAR(100) NULL;
END
GO

IF COL_LENGTH('dbo.TaiKhoanNganHang', 'LaTaiKhoanApi') IS NULL
BEGIN
    ALTER TABLE dbo.TaiKhoanNganHang
    ADD LaTaiKhoanApi BIT NOT NULL
        CONSTRAINT DF_TaiKhoanNganHang_LaTaiKhoanApi DEFAULT 0;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_ThanhToan_MaGiaoDichNganHang'
      AND object_id = OBJECT_ID(N'dbo.ThanhToan')
)
BEGIN
    CREATE UNIQUE INDEX UX_ThanhToan_MaGiaoDichNganHang
    ON dbo.ThanhToan(MaGiaoDichNganHang)
    WHERE MaGiaoDichNganHang IS NOT NULL;
END
GO

/* ============================================================================
   2. GOI DICH VU (PHAN HANG THEO SO PHONG)
   ============================================================================ */

IF OBJECT_ID(N'dbo.GoiDichVu', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GoiDichVu (
        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaGoi VARCHAR(50) NOT NULL,                       -- FREE, BASIC, PRO, ENTERPRISE
        TenGoi NVARCHAR(150) NOT NULL,                    -- Ten hien thi goi
        SoPhongToiThieu INT NOT NULL CONSTRAINT DF_GoiDichVu_Min DEFAULT 0,
        SoPhongToiDa INT NULL,                            -- NULL: khong gioi han
        LaGoiMienPhi BIT NOT NULL CONSTRAINT DF_GoiDichVu_Free DEFAULT 0,
        ChoPhepDungThu BIT NOT NULL CONSTRAINT DF_GoiDichVu_Trial DEFAULT 0,
        SoNgayDungThu INT NOT NULL CONSTRAINT DF_GoiDichVu_TrialDays DEFAULT 0,
        MoTa NVARCHAR(500) NULL,
        ThuTuHienThi INT NOT NULL CONSTRAINT DF_GoiDichVu_Sort DEFAULT 1,
        TrangThai BIT NOT NULL CONSTRAINT DF_GoiDichVu_TrangThai DEFAULT 1,
        NgayTao DATETIME2 NOT NULL CONSTRAINT DF_GoiDichVu_NgayTao DEFAULT SYSDATETIME(),
        CONSTRAINT UQ_GoiDichVu_MaGoi UNIQUE (MaGoi),
        CONSTRAINT CK_GoiDichVu_Phong CHECK (
            SoPhongToiThieu >= 0 AND (SoPhongToiDa IS NULL OR SoPhongToiDa >= SoPhongToiThieu)
        ),
        CONSTRAINT CK_GoiDichVu_DungThu CHECK (SoNgayDungThu >= 0)
    );
END
GO

/* ============================================================================
   3. BANG GIA GOI DICH VU (CHU KY: 3 THANG, 6 THANG, 1 NAM, 2 NAM...)
   ============================================================================ */

IF OBJECT_ID(N'dbo.BangGiaGoiDichVu', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BangGiaGoiDichVu (
        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        GoiDichVuId BIGINT NOT NULL,
        SoThang INT NOT NULL,                             -- 3, 6, 12, 24...
        TenChuKy NVARCHAR(100) NOT NULL,                  -- 3 tháng, 6 tháng, 1 năm, 2 năm
        GiaGoc DECIMAL(18,2) NOT NULL,
        PhanTramGiam DECIMAL(5,2) NOT NULL CONSTRAINT DF_BGGDV_Giam DEFAULT 0,
        GiaThanhToan DECIMAL(18,2) NOT NULL,
        TrangThai BIT NOT NULL CONSTRAINT DF_BGGDV_TrangThai DEFAULT 1,
        NgayTao DATETIME2 NOT NULL CONSTRAINT DF_BGGDV_NgayTao DEFAULT SYSDATETIME(),
        CONSTRAINT FK_BGGDV_GoiDichVu FOREIGN KEY (GoiDichVuId) REFERENCES dbo.GoiDichVu(Id),
        CONSTRAINT UQ_BGGDV_Goi_Thang UNIQUE (GoiDichVuId, SoThang),
        CONSTRAINT CK_BGGDV_SoThang CHECK (SoThang > 0),
        CONSTRAINT CK_BGGDV_Gia CHECK (GiaGoc >= 0 AND PhanTramGiam >= 0 AND PhanTramGiam <= 100 AND GiaThanhToan >= 0)
    );
END
GO

/* ============================================================================
   4. DANG KY GOI CUA CHU TRO (MIEN PHI / DUNG THU / TRA PHI)
   ============================================================================ */

IF OBJECT_ID(N'dbo.DangKyGoiChuTro', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DangKyGoiChuTro (
        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ChuTroId BIGINT NOT NULL,
        GoiDichVuId BIGINT NOT NULL,
        SoThang INT NOT NULL CONSTRAINT DF_DKGCT_SoThang DEFAULT 0, -- 0: mien phi / dung thu
        LoaiDangKy VARCHAR(30) NOT NULL,                  -- MienPhi, DungThu, TraPhi
        SoPhongToiDa INT NULL,                            -- Chup gioi han phong tai thoi diem dang ky
        GiaDaMua DECIMAL(18,2) NOT NULL CONSTRAINT DF_DKGCT_Gia DEFAULT 0,
        NgayBatDau DATETIME2 NOT NULL,
        NgayKetThuc DATETIME2 NULL,                       -- NULL: khong thoi han (goi mien phi)
        TrangThai VARCHAR(30) NOT NULL,                   -- ChoThanhToan, DangDungThu, DangHieuLuc, HetHan, DaHuy
        DaSuDungDungThu BIT NOT NULL CONSTRAINT DF_DKGCT_TrialUsed DEFAULT 0,
        GhiChu NVARCHAR(500) NULL,
        NgayTao DATETIME2 NOT NULL CONSTRAINT DF_DKGCT_NgayTao DEFAULT SYSDATETIME(),
        NgayCapNhat DATETIME2 NULL,
        CONSTRAINT FK_DKGCT_ChuTro FOREIGN KEY (ChuTroId) REFERENCES dbo.ChuTro(Id),
        CONSTRAINT FK_DKGCT_GoiDichVu FOREIGN KEY (GoiDichVuId) REFERENCES dbo.GoiDichVu(Id),
        CONSTRAINT CK_DKGCT_Loai CHECK (LoaiDangKy IN ('MienPhi','DungThu','TraPhi')),
        CONSTRAINT CK_DKGCT_TrangThai CHECK (TrangThai IN ('ChoThanhToan','DangDungThu','DangHieuLuc','HetHan','DaHuy')),
        CONSTRAINT CK_DKGCT_Gia CHECK (GiaDaMua >= 0 AND SoThang >= 0),
        CONSTRAINT CK_DKGCT_Ngay CHECK (NgayKetThuc IS NULL OR NgayKetThuc >= NgayBatDau)
    );

    CREATE INDEX IX_DKGCT_ChuTro_TrangThai
    ON dbo.DangKyGoiChuTro(ChuTroId, TrangThai, NgayKetThuc);
END
GO

/* ============================================================================
   5. DON MUA GOI SU DUNG (DOI SOAT QUA VIETQR + WEBHOOK/API)
   ============================================================================ */

IF OBJECT_ID(N'dbo.DonMuaGoi', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DonMuaGoi (
        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaDonHang VARCHAR(60) NOT NULL,                   -- Noi dung chuyen khoan doi soat: PKG-...
        ChuTroId BIGINT NOT NULL,
        GoiDichVuId BIGINT NOT NULL,
        BangGiaGoiDichVuId BIGINT NOT NULL,
        SoThang INT NOT NULL,
        SoTien DECIMAL(18,2) NOT NULL,
        PhuongThuc VARCHAR(30) NOT NULL CONSTRAINT DF_DMG_PhuongThuc DEFAULT 'VietQR',
        TrangThai VARCHAR(30) NOT NULL CONSTRAINT DF_DMG_TrangThai DEFAULT 'ChoThanhToan',
        MaGiaoDichNganHang VARCHAR(200) NULL,
        NgayThanhToan DATETIME2 NULL,
        HanThanhToan DATETIME2 NOT NULL,
        DangKyGoiId BIGINT NULL,                          -- Lien ket ban ghi DangKyGoiChuTro sau khi kich hoat
        GhiChu NVARCHAR(500) NULL,
        NgayTao DATETIME2 NOT NULL CONSTRAINT DF_DMG_NgayTao DEFAULT SYSDATETIME(),
        CONSTRAINT FK_DMG_ChuTro FOREIGN KEY (ChuTroId) REFERENCES dbo.ChuTro(Id),
        CONSTRAINT FK_DMG_GoiDichVu FOREIGN KEY (GoiDichVuId) REFERENCES dbo.GoiDichVu(Id),
        CONSTRAINT FK_DMG_BangGia FOREIGN KEY (BangGiaGoiDichVuId) REFERENCES dbo.BangGiaGoiDichVu(Id),
        CONSTRAINT FK_DMG_DangKyGoi FOREIGN KEY (DangKyGoiId) REFERENCES dbo.DangKyGoiChuTro(Id),
        CONSTRAINT UQ_DMG_MaDonHang UNIQUE (MaDonHang),
        CONSTRAINT CK_DMG_SoTien CHECK (SoTien >= 0 AND SoThang > 0),
        CONSTRAINT CK_DMG_TrangThai CHECK (TrangThai IN ('ChoThanhToan','DaThanhToan','DaHuy','HetHan'))
    );

    CREATE INDEX IX_DMG_ChuTro_TrangThai
    ON dbo.DonMuaGoi(ChuTroId, TrangThai, NgayTao DESC);
END
GO

/* ============================================================================
   6. CAU HINH NGAN HANG BAT BUOC TOAN HE THONG (KHONG GAN CUNG TRONG WEB.CONFIG)
   ============================================================================ */

IF OBJECT_ID(N'dbo.CauHinhNganHangHeThong', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CauHinhNganHangHeThong (
        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        MaNganHang VARCHAR(50) NOT NULL,                  -- Ma VietQR ngan hang bat buoc (VD: MB, ACB, VCB, BIDV, ICB)
        TenNganHang NVARCHAR(200) NOT NULL,
        TenNhaCungCapWebhook NVARCHAR(100) NULL,          -- VD: SePay, Casso, DirectBankAPI
        WebhookApiKeyHash NVARCHAR(500) NULL,             -- SHA-256 hex cua API key nhan webhook (khong luu plain text)
        ApiEndpoint NVARCHAR(500) NULL,                   -- Endpoint API ngan hang/doi tac neu goi pull doi soat
        ApiKeyEnvName VARCHAR(100) NULL,                  -- Ten bien moi truong / appSettings chua bearer token API pull
        BatBuocCungNganHang BIT NOT NULL CONSTRAINT DF_CHNH_BatBuoc DEFAULT 1,
        ChoPhepTuDongDoiSoat BIT NOT NULL CONSTRAINT DF_CHNH_Auto DEFAULT 1,
        SoTaiKhoanNhanTienGoi VARCHAR(50) NULL,           -- STK cua nen tang tai ngan hang bat buoc de thu phi goi dich vu
        TenChuTaiKhoanNhanTienGoi NVARCHAR(200) NULL,
        TrangThai BIT NOT NULL CONSTRAINT DF_CHNH_TrangThai DEFAULT 1,
        GhiChu NVARCHAR(500) NULL,
        NgayTao DATETIME2 NOT NULL CONSTRAINT DF_CHNH_NgayTao DEFAULT SYSDATETIME(),
        NgayCapNhat DATETIME2 NULL
    );

    -- Chi cho phep 1 ngan hang bat buoc dang kich hoat tai mot thoi diem
    CREATE UNIQUE INDEX UX_CHNH_SingleActive
    ON dbo.CauHinhNganHangHeThong(TrangThai)
    WHERE TrangThai = 1;
END
GO

/* ============================================================================
   7. NHAT KY WEBHOOK / API DOI SOAT NGAN HANG (DAM BAO IDEMPOTENCY)
   ============================================================================ */

IF OBJECT_ID(N'dbo.NhatKyWebhookNganHang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NhatKyWebhookNganHang (
        Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        NganHangMa VARCHAR(50) NULL,
        MaGiaoDichNganHang VARCHAR(200) NOT NULL,         -- UNIQUE de tranh xu ly trung 1 giao dich
        SoTaiKhoanNhan VARCHAR(50) NULL,
        SoTien DECIMAL(18,2) NOT NULL CONSTRAINT DF_NKWH_SoTien DEFAULT 0,
        NoiDungChuyenKhoan NVARCHAR(1000) NULL,
        LoaiThamChieu VARCHAR(30) NOT NULL CONSTRAINT DF_NKWH_Loai DEFAULT 'KhongXacDinh', -- HoaDon, DonMuaGoi, KhongXacDinh
        MaThamChieu VARCHAR(100) NULL,
        DoiTuongId BIGINT NULL,                           -- HoaDon.Id hoac DonMuaGoi.Id
        TrangThaiXuLy VARCHAR(30) NOT NULL CONSTRAINT DF_NKWH_TrangThai DEFAULT 'ChoDoiSoat', -- DaXuLy, TrungLap, BoQua, Loi, ChoDoiSoat
        ThongBaoXuLy NVARCHAR(1000) NULL,
        PayloadGoc NVARCHAR(MAX) NULL,
        NguonDuLieu VARCHAR(30) NOT NULL CONSTRAINT DF_NKWH_Nguon DEFAULT 'Webhook', -- Webhook, ApiPoll, ThuCong
        NgayGiaoDichNganHang DATETIME2 NULL,
        NgayNhan DATETIME2 NOT NULL CONSTRAINT DF_NKWH_NgayNhan DEFAULT SYSDATETIME(),
        NgayXuLy DATETIME2 NULL,
        CONSTRAINT UQ_NKWH_MaGiaoDich UNIQUE (MaGiaoDichNganHang),
        CONSTRAINT CK_NKWH_Loai CHECK (LoaiThamChieu IN ('HoaDon','DonMuaGoi','KhongXacDinh')),
        CONSTRAINT CK_NKWH_TrangThai CHECK (TrangThaiXuLy IN ('DaXuLy','TrungLap','BoQua','Loi','ChoDoiSoat')),
        CONSTRAINT CK_NKWH_Nguon CHECK (NguonDuLieu IN ('Webhook','ApiPoll','ThuCong'))
    );

    CREATE INDEX IX_NKWH_ThamChieu
    ON dbo.NhatKyWebhookNganHang(LoaiThamChieu, DoiTuongId, NgayNhan DESC);
END
GO

/* ============================================================================
   8. DU LIEU MAU: GOI DICH VU, CHU KY GIA & NGAN HANG BAT BUOC MAC DINH
   ============================================================================ */

IF NOT EXISTS (SELECT 1 FROM dbo.GoiDichVu WHERE MaGoi = 'FREE')
BEGIN
    INSERT INTO dbo.GoiDichVu (MaGoi, TenGoi, SoPhongToiThieu, SoPhongToiDa, LaGoiMienPhi, ChoPhepDungThu, SoNgayDungThu, MoTa, ThuTuHienThi, TrangThai)
    VALUES ('FREE', N'Gói Miễn phí', 0, 9, 1, 0, 0, N'Dành cho chủ trọ quản lý dưới 10 phòng (miễn phí trọn đời).', 1, 1);
END

IF NOT EXISTS (SELECT 1 FROM dbo.GoiDichVu WHERE MaGoi = 'BASIC')
BEGIN
    INSERT INTO dbo.GoiDichVu (MaGoi, TenGoi, SoPhongToiThieu, SoPhongToiDa, LaGoiMienPhi, ChoPhepDungThu, SoNgayDungThu, MoTa, ThuTuHienThi, TrangThai)
    VALUES ('BASIC', N'Gói Cơ bản (10–20 phòng)', 10, 20, 0, 1, 14, N'Dành cho nhà trọ quy mô từ 10 đến 20 phòng. Hỗ trợ dùng thử 14 ngày.', 2, 1);
END

IF NOT EXISTS (SELECT 1 FROM dbo.GoiDichVu WHERE MaGoi = 'PRO')
BEGIN
    INSERT INTO dbo.GoiDichVu (MaGoi, TenGoi, SoPhongToiThieu, SoPhongToiDa, LaGoiMienPhi, ChoPhepDungThu, SoNgayDungThu, MoTa, ThuTuHienThi, TrangThai)
    VALUES ('PRO', N'Gói Chuyên nghiệp (21–50 phòng)', 21, 50, 0, 1, 14, N'Dành cho nhà trọ quy mô từ 21 đến 50 phòng. Hỗ trợ dùng thử 14 ngày.', 3, 1);
END

IF NOT EXISTS (SELECT 1 FROM dbo.GoiDichVu WHERE MaGoi = 'ENTERPRISE')
BEGIN
    INSERT INTO dbo.GoiDichVu (MaGoi, TenGoi, SoPhongToiThieu, SoPhongToiDa, LaGoiMienPhi, ChoPhepDungThu, SoNgayDungThu, MoTa, ThuTuHienThi, TrangThai)
    VALUES ('ENTERPRISE', N'Gói Doanh nghiệp (Trên 50 phòng)', 51, NULL, 0, 1, 14, N'Không giới hạn số phòng, phù hợp chuỗi nhà trọ và căn hộ dịch vụ.', 4, 1);
END
GO

DECLARE @BasicId BIGINT = (SELECT Id FROM dbo.GoiDichVu WHERE MaGoi = 'BASIC');
DECLARE @ProId BIGINT = (SELECT Id FROM dbo.GoiDichVu WHERE MaGoi = 'PRO');
DECLARE @EntId BIGINT = (SELECT Id FROM dbo.GoiDichVu WHERE MaGoi = 'ENTERPRISE');

DECLARE @Prices TABLE (
    GoiDichVuId BIGINT,
    SoThang INT,
    TenChuKy NVARCHAR(100),
    GiaGoc DECIMAL(18,2),
    PhanTramGiam DECIMAL(5,2),
    GiaThanhToan DECIMAL(18,2)
);

-- Goi BASIC (10-20 phong): don gia tham khao 99.000d / thang
INSERT INTO @Prices VALUES
(@BasicId, 3,  N'3 tháng',  297000,  0,   297000),
(@BasicId, 6,  N'6 tháng',  594000,  10,  534600),
(@BasicId, 12, N'1 năm',    1188000, 15,  1009800),
(@BasicId, 24, N'2 năm',    2376000, 25,  1782000),

-- Goi PRO (21-50 phong): don gia tham khao 199.000d / thang
(@ProId, 3,  N'3 tháng',  597000,  0,   597000),
(@ProId, 6,  N'6 tháng',  1194000, 10,  1074600),
(@ProId, 12, N'1 năm',    2388000, 15,  2029800),
(@ProId, 24, N'2 năm',    4776000, 25,  3582000),

-- Goi ENTERPRISE (>50 phong): don gia tham khao 399.000d / thang
(@EntId, 3,  N'3 tháng',  1197000, 0,   1197000),
(@EntId, 6,  N'6 tháng',  2394000, 10,  2154600),
(@EntId, 12, N'1 năm',    4788000, 15,  4069800),
(@EntId, 24, N'2 năm',    9576000, 25,  7182000);

INSERT INTO dbo.BangGiaGoiDichVu (GoiDichVuId, SoThang, TenChuKy, GiaGoc, PhanTramGiam, GiaThanhToan, TrangThai)
SELECT p.GoiDichVuId, p.SoThang, p.TenChuKy, p.GiaGoc, p.PhanTramGiam, p.GiaThanhToan, 1
FROM @Prices p
WHERE p.GoiDichVuId IS NOT NULL
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.BangGiaGoiDichVu x
      WHERE x.GoiDichVuId = p.GoiDichVuId
        AND x.SoThang = p.SoThang
  );
GO

-- Khoi tao 1 ngan hang bat buoc mau (chua co STK that hay API key bi mat)
-- Quan tri vien cap nhat SoTaiKhoanNhanTienGoi, TenChuTaiKhoanNhanTienGoi va WebhookApiKeyHash (SHA-256 hex) khi trien khai.
IF NOT EXISTS (SELECT 1 FROM dbo.CauHinhNganHangHeThong WHERE TrangThai = 1)
BEGIN
    INSERT INTO dbo.CauHinhNganHangHeThong (
        MaNganHang,
        TenNganHang,
        TenNhaCungCapWebhook,
        WebhookApiKeyHash,
        ApiEndpoint,
        ApiKeyEnvName,
        BatBuocCungNganHang,
        ChoPhepTuDongDoiSoat,
        SoTaiKhoanNhanTienGoi,
        TenChuTaiKhoanNhanTienGoi,
        TrangThai,
        GhiChu
    )
    VALUES (
        'MB',
        N'MBBank - Ngân hàng TMCP Quân Đội',
        N'SePay / Direct Webhook',
        NULL, -- Cap nhat SHA-256 hex cua webhook API key khi trien khai: CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '<YOUR_SECRET>'), 2)
        NULL, -- Cap nhat URL API ngan hang/doi tac neu dung co che chu dong call API doi soat
        'BANK_API_TOKEN',
        1,
        1,
        NULL, -- Cap nhat so tai khoan nen tang nhan tien mua goi
        NULL, -- Cap nhat ten chu tai khoan nen tang
        1,
        N'Ngân hàng bắt buộc mặc định toàn hệ thống. Tất cả chủ trọ phải liên kết tài khoản thuộc ngân hàng này để đối soát tự động.'
    );
END
GO
