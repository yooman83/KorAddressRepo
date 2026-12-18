CREATE TABLE dbo.RoadAddress_Eng (
    RoadAddrMgmtNo      CHAR(26)      NOT NULL, -- 도로명주소관리번호 (PK / FK -> RoadAddress_Kor)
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
GO