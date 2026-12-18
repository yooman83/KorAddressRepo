-- 1. Main table: 도로명주소 한글 (rnaddrkor_*_utf8.txt - 23 columns)
CREATE TABLE dbo.RoadAddress_Kor　 (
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
GO

