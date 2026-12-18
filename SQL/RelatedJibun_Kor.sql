-- 2. Child table: 관련지번 (jibun_rnaddrkor_*_utf8.txt - 13 columns)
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
GO