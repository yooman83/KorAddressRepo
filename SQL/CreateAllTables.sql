-- Creates all 4 address tables in Azure SQL Database / LocalDB
-- Run Indexes.sql AFTER bulk-loading your data for fastest import speed.

-- 1. dbo.RoadAddress_Kor (rnaddrkor_*_utf8.txt - 23 columns)
IF OBJECT_ID('dbo.RoadAddress_Kor', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoadAddress_Kor (
        RoadAddrMgmtNo      CHAR(26)       NOT NULL, -- 도로명주소관리번호 (PK)
        LegalDongCode       CHAR(10)       NOT NULL, -- 법정동코드
        SidoName            NVARCHAR(40)   NULL,     -- 시도명
        SigunguName         NVARCHAR(40)   NULL,     -- 시군구명
        LegalEmdName        NVARCHAR(40)   NULL,     -- 법정읍면동명
        LegalRiName         NVARCHAR(40)   NULL,     -- 법정리명
        MountainYn          CHAR(1)        NOT NULL, -- 산여부 (0: 대지, 1: 산)
        JibunMainNo         INT            NOT NULL, -- 지번본번(번지)
        JibunSubNo          INT            NOT NULL, -- 지번부번(호)
        RoadCode            CHAR(12)       NOT NULL, -- 도로명코드
        RoadName            NVARCHAR(80)   NULL,     -- 도로명
        UndergroundYn       CHAR(1)        NOT NULL, -- 지하여부 (0: 지상, 1: 지하, 2: 공중, 3: 수상)
        BuildingMainNo      INT            NOT NULL, -- 건물본번
        BuildingSubNo       INT            NOT NULL, -- 건물부번
        AdminDongCode       VARCHAR(60)    NULL,     -- 행정동코드
        AdminDongName       NVARCHAR(60)   NULL,     -- 행정동명
        PostalCode          CHAR(5)        NULL,     -- 기초구역번호 (우편번호)
        PrevRoadAddr        NVARCHAR(400)  NULL,     -- 이전도로명주소
        EffectiveDate       CHAR(8)        NULL,     -- 효력발생일 (YYYYMMDD)
        ApartmentYn         CHAR(1)        NULL,     -- 공동주택구분 (0: 비공동주택, 1: 공동주택)
        ChangeReasonCode    CHAR(2)        NULL,     -- 이동사유코드 (31: 신규, 34: 수정, 63: 폐지)
        RegistryBldgName    NVARCHAR(400)  NULL,     -- 건축물대장건물명
        SigunguBldgName     NVARCHAR(400)  NULL,     -- 시군구용건물명

        CONSTRAINT PK_RoadAddress PRIMARY KEY CLUSTERED (RoadAddrMgmtNo)
    );
END
GO

-- 2. dbo.RelatedJibun_Kor (jibun_rnaddrkor_*_utf8.txt - 13 columns)
IF OBJECT_ID('dbo.RelatedJibun_Kor', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.RelatedJibun_Kor (
        RoadAddrMgmtNo      CHAR(26)       NOT NULL, -- 도로명주소관리번호 (FK -> RoadAddress_Kor)
        LegalDongCode       CHAR(10)       NOT NULL, -- 법정동코드
        SidoName            NVARCHAR(40)   NULL,     -- 시도명
        SigunguName         NVARCHAR(40)   NULL,     -- 시군구명
        LegalEmdName        NVARCHAR(40)   NULL,     -- 법정읍면동명
        LegalRiName         NVARCHAR(40)   NULL,     -- 법정리명
        MountainYn          CHAR(1)        NOT NULL, -- 산여부 (0: 대지, 1: 산)
        JibunMainNo         INT            NOT NULL, -- 지번본번(번지)
        JibunSubNo          INT            NOT NULL, -- 지번부번(호)
        RoadCode            CHAR(12)       NOT NULL, -- 도로명코드
        UndergroundYn       CHAR(1)        NOT NULL, -- 지하여부
        BuildingMainNo      INT            NOT NULL, -- 건물본번
        BuildingSubNo       INT            NOT NULL, -- 건물부번

        CONSTRAINT PK_RelatedJibun PRIMARY KEY CLUSTERED (
            RoadAddrMgmtNo, LegalDongCode, MountainYn, JibunMainNo, JibunSubNo
        ),
        CONSTRAINT FK_RelatedJibun_RoadAddress FOREIGN KEY (RoadAddrMgmtNo)
            REFERENCES dbo.RoadAddress_Kor (RoadAddrMgmtNo)
    );
END
GO

-- 3. dbo.RoadAddress_Eng (rneng_*.txt - 16 columns)
IF OBJECT_ID('dbo.RoadAddress_Eng', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.RoadAddress_Eng (
        RoadAddrMgmtNo      CHAR(26)      NOT NULL, -- 도로명주소관리번호 (PK)
        LegalDongCode       CHAR(10)      NOT NULL, -- 법정동코드
        SidoNameEng         VARCHAR(40)   NULL,     -- 영문시도명 (e.g. Seoul)
        SigunguNameEng      VARCHAR(40)   NULL,     -- 영문시군구명 (e.g. Jongno-gu)
        LegalEmdNameEng     VARCHAR(40)   NULL,     -- 영문법정읍면동명 (e.g. Cheongun-dong)
        LegalRiNameEng      VARCHAR(40)   NULL,     -- 영문법정리명
        RoadCode            CHAR(12)      NOT NULL, -- 도로명코드
        RoadNameEng         VARCHAR(80)   NULL,     -- 영문도로명 (e.g. Jahamun-ro)
        UndergroundYn       CHAR(1)       NOT NULL, -- 지하여부 (0: 지상, 1: 지하, 2: 공중, 3: 수상)
        BuildingMainNo      INT           NOT NULL, -- 건물본번
        BuildingSubNo       INT           NOT NULL, -- 건물부번
        PostalCode          CHAR(5)       NULL,     -- 기초구역번호 (우편번호)
        MountainYn          CHAR(1)       NOT NULL, -- 산여부 (0: 대지, 1: 산)
        JibunMainNo         INT           NOT NULL, -- 지번본번(번지)
        JibunSubNo          INT           NOT NULL, -- 지번부번(호)
        EffectiveDate       CHAR(8)       NULL,     -- 효력발생일 (YYYYMMDD)

        CONSTRAINT PK_RoadAddress_Eng PRIMARY KEY CLUSTERED (RoadAddrMgmtNo)
    );
END
GO

-- 4. dbo.EngAddress (rn_*.txt - 18 columns)
IF OBJECT_ID('dbo.EngAddress', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EngAddress (
        LegalDongCode       CHAR(10)     NOT NULL, -- 1. 법정동코드 (PK2)
        SidoNameEng         VARCHAR(40)  NULL,     -- 2. 영문 시도명
        SigunguNameEng      VARCHAR(40)  NULL,     -- 3. 영문 시군구명
        LegalEmdNameEng     VARCHAR(40)  NULL,     -- 4. 영문 법정읍면동명
        LegalRiNameEng      VARCHAR(40)  NULL,     -- 5. 영문 법정리명
        MountainYn          CHAR(1)      NOT NULL, -- 6. 산여부 (0: 대지, 1: 산) (PK3)
        JibunMainNo         INT          NOT NULL, -- 7. 지번본번(번지) (PK4)
        JibunSubNo          INT          NOT NULL, -- 8. 지번부번(호) (PK5)
        RoadCode            CHAR(12)     NOT NULL, -- 9. 도로명코드
        RoadNameEng         VARCHAR(80)  NULL,     -- 10. 영문 도로명
        UndergroundYn       CHAR(1)      NOT NULL, -- 11. 지하여부 (0: 지상, 1: 지하, 2: 공중, 3: 수상)
        BuildingMainNo      INT          NOT NULL, -- 12. 건물본번
        BuildingSubNo       INT          NOT NULL, -- 13. 건물부번
        BldgMgmtNo          CHAR(25)     NOT NULL, -- 14. 건물관리번호 (PK1)
        PostalCode          CHAR(5)      NULL,     -- 15. 우편번호
        ChangeReasonCode    VARCHAR(8)   NULL,     -- 16. 이동사유코드 (31: 생성, 34: 변동, 63: 삭제)
        ApartmentYn         CHAR(1)      NULL,     -- 17. 공동주택여부 (0: 비공동주택, 1: 공동주택)
        RepJibunYn          CHAR(1)      NULL,     -- 18. 대표지번여부 (0: 관련지번, 1: 대표지번)

        CONSTRAINT PK_EngAddress PRIMARY KEY CLUSTERED (
            BldgMgmtNo, LegalDongCode, MountainYn, JibunMainNo, JibunSubNo
        )
    );
END
GO
