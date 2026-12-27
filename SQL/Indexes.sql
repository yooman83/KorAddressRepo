-- Non-clustered indexes for TestDB (LocalDB & Azure SQL)

-- 1. dbo.RoadAddress_Kor
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RoadAddress_Kor_RoadName' AND object_id = OBJECT_ID('dbo.RoadAddress_Kor'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_RoadAddress_Kor_RoadName
    ON dbo.RoadAddress_Kor (RoadName, BuildingMainNo, BuildingSubNo, UndergroundYn, SidoName, SigunguName)
    INCLUDE (RoadAddrMgmtNo, PostalCode, ApartmentYn, RegistryBldgName, SigunguBldgName, LegalEmdName);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RoadAddress_Kor_LegalEmdName' AND object_id = OBJECT_ID('dbo.RoadAddress_Kor'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_RoadAddress_Kor_LegalEmdName
    ON dbo.RoadAddress_Kor (LegalEmdName, MountainYn, JibunMainNo, JibunSubNo, SidoName, SigunguName, LegalRiName)
    INCLUDE (RoadAddrMgmtNo);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RoadAddress_Kor_PostalCode' AND object_id = OBJECT_ID('dbo.RoadAddress_Kor'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_RoadAddress_Kor_PostalCode
    ON dbo.RoadAddress_Kor (PostalCode);
END
GO

-- 2. dbo.RelatedJibun_Kor
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RelatedJibun_Kor_LegalEmdName' AND object_id = OBJECT_ID('dbo.RelatedJibun_Kor'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_RelatedJibun_Kor_LegalEmdName
    ON dbo.RelatedJibun_Kor (LegalEmdName, MountainYn, JibunMainNo, JibunSubNo, SidoName, SigunguName, LegalRiName)
    INCLUDE (RoadAddrMgmtNo);
END
GO

-- 3. dbo.RoadAddress_Eng
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RoadAddress_Eng_RoadNameEng' AND object_id = OBJECT_ID('dbo.RoadAddress_Eng'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_RoadAddress_Eng_RoadNameEng
    ON dbo.RoadAddress_Eng (RoadNameEng, BuildingMainNo, BuildingSubNo, UndergroundYn, SidoNameEng, SigunguNameEng)
    INCLUDE (RoadAddrMgmtNo, PostalCode, LegalEmdNameEng, LegalRiNameEng, MountainYn, JibunMainNo, JibunSubNo);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RoadAddress_Eng_PostalCode' AND object_id = OBJECT_ID('dbo.RoadAddress_Eng'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_RoadAddress_Eng_PostalCode
    ON dbo.RoadAddress_Eng (PostalCode);
END
GO

-- 4. dbo.EngAddress
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_EngAddress_LegalEmdNameEng' AND object_id = OBJECT_ID('dbo.EngAddress'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_EngAddress_LegalEmdNameEng
    ON dbo.EngAddress (LegalEmdNameEng, MountainYn, JibunMainNo, JibunSubNo, SidoNameEng, SigunguNameEng, LegalRiNameEng, RepJibunYn)
    INCLUDE (RoadNameEng, UndergroundYn, BuildingMainNo, BuildingSubNo, PostalCode);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_EngAddress_RoadNameEng' AND object_id = OBJECT_ID('dbo.EngAddress'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_EngAddress_RoadNameEng
    ON dbo.EngAddress (RoadNameEng, BuildingMainNo, BuildingSubNo, UndergroundYn);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_EngAddress_PostalCode' AND object_id = OBJECT_ID('dbo.EngAddress'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_EngAddress_PostalCode
    ON dbo.EngAddress (PostalCode);
END
GO
