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
GO