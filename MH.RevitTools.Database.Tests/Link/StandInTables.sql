-- A stand-in for the MH_Database tables the add-in reads: the columns it uses, with the real types,
-- and a few known rows. Tests the add-in's queries without touching the real database.
CREATE TABLE dbo.Projects (
    ProjectId int NOT NULL PRIMARY KEY, ProjectNumber int NOT NULL, ProjectSubNumber int NOT NULL, Name nvarchar(450) NOT NULL);
CREATE TABLE dbo.ComponentCategories (
    ComponentCategoryId int NOT NULL PRIMARY KEY, Code nvarchar(10) NOT NULL, Name nvarchar(100) NOT NULL);
CREATE TABLE dbo.Objects (
    ObjectEntityId int NOT NULL PRIMARY KEY, Name nvarchar(450) NOT NULL, ComponentCategoryId int NULL,
    BauteilNummer int NULL, BauteilUnterNummer int NULL);
CREATE TABLE dbo.ParameterSets (ParameterSetId int NOT NULL PRIMARY KEY, Code nvarchar(3) NOT NULL);
CREATE TABLE dbo.ParameterGroups (ParameterGroupId int NOT NULL PRIMARY KEY, Code nvarchar(3) NOT NULL);
CREATE TABLE dbo.RevitDisciplines (RevitDisciplineId int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL);
CREATE TABLE dbo.RevitDataTypes (
    RevitDataTypeId int NOT NULL PRIMARY KEY, RevitDisciplineId int NOT NULL, Name nvarchar(100) NOT NULL);
CREATE TABLE dbo.Parameters (
    ParameterId int NOT NULL PRIMARY KEY, Name nvarchar(200) NOT NULL, DataType nvarchar(max) NOT NULL,
    Unit nvarchar(max) NOT NULL, ParameterSetId int NULL, ParameterGroupId int NULL, RevitCategory nvarchar(50) NULL,
    SharedParameterGuid uniqueidentifier NOT NULL, RevitName nvarchar(250) NULL, Code nvarchar(5) NULL,
    Pset nvarchar(255) NULL, RevitDataTypeId int NULL);
CREATE TABLE dbo.ProjectObjectParameters (
    ProjectId int NOT NULL, ObjectEntityId int NOT NULL, ParameterId int NOT NULL, Value nvarchar(2000) NOT NULL);
CREATE TABLE dbo.MaterialCategories (
    MaterialCategoryId int NOT NULL PRIMARY KEY, Code nvarchar(10) NOT NULL, Name nvarchar(100) NOT NULL,
    IsProjectSpecific bit NOT NULL, CodeProjectNumber int NULL, CodeProjectSubNumber int NULL);
CREATE TABLE dbo.MaterialGroups (MaterialGroupId int NOT NULL PRIMARY KEY, Code nvarchar(3) NOT NULL, Name nvarchar(100) NOT NULL);
CREATE TABLE dbo.RevitAppearances (
    RevitAppearanceId int NOT NULL PRIMARY KEY, SurfacePattern nvarchar(100) NULL, CutPattern nvarchar(100) NULL);
CREATE TABLE dbo.Materials (
    MaterialId int NOT NULL PRIMARY KEY, Name nvarchar(200) NOT NULL, ProjectId int NULL, MaterialCategoryId int NULL,
    MaterialGroupId int NULL, MaterialNumber int NULL, RevitAppearanceId int NULL, LegacyNumber int NULL,
    AlternativeName nvarchar(200) NULL, Designation nvarchar(200) NULL, Note nvarchar(max) NULL, Norm nvarchar(200) NULL);
CREATE TABLE dbo.MaterialParameterValues (
    MaterialId int NOT NULL, ParameterId int NOT NULL, ProjectId int NULL, Value nvarchar(max) NULL);
CREATE TABLE dbo.ProjectObjects (
    ProjectId int NOT NULL, ObjectEntityId int NOT NULL, MaterialId int NULL);
CREATE TABLE dbo.AuditLogs (
    AuditLogId bigint NOT NULL PRIMARY KEY, OccurredAtUtc datetime2 NOT NULL, UserDisplay nvarchar(200) NOT NULL,
    EntityName nvarchar(200) NOT NULL, EntityKey nvarchar(400) NOT NULL);
CREATE TABLE dbo.AppSettings ([Key] nvarchar(100) NOT NULL PRIMARY KEY, [Value] nvarchar(max) NULL);
GO
INSERT dbo.Projects VALUES
    (13, 1761, 1, N'Ulm'),
    (1, 1760, 1, N'2. S-Bahn-Stammstrecke München');
INSERT dbo.ComponentCategories VALUES
    (2, N'BT', N'Bauteil'),
    (4, N'et', N'Einbauteil');
INSERT dbo.Objects VALUES
    (69, N'Bodenplatte', 2, 1101, 1),            -- BT-1101-01
    (392, N'Schlitzrinne links', 4, 2101, 12),   -- ET-2101-12: the code in capitals, two-digit Unternummer
    (290, N'Schlitzrinne', NULL, NULL, NULL),    -- no Bauteil-ID, so its values are left out
    (70, N'Decke', 2, 1102, 1),                  -- BT-1102-01, made of a material without a full ID
    (71, N'Wand', 2, 1103, 1),                   -- BT-1103-01, made of nothing yet
    (72, N'Stütze', 2, 1104, 1);                 -- BT-1104-01, made of another project's material
INSERT dbo.ParameterSets VALUES (1, N'BAU'), (2, N'MAT');
INSERT dbo.ParameterGroups VALUES (1, N'GEO'), (2, N'BES');
INSERT dbo.Parameters (ParameterId, Name, DataType, Unit, ParameterSetId, ParameterGroupId, RevitCategory, SharedParameterGuid, RevitName) VALUES
    (61, N'Dicke', N'Double', N'm', 1, 1, N'Allgemeines Modell',
        '3f1c2a6e-8b4d-4c1e-9a7f-61d1c4e0a061', N'BAU-GEO-Dicke'),
    (140, N'Bezeichnung', N'String', N'', 2, 2, N'Material',
        '0c5e9b7a-2d3f-4a8b-b1c6-140d2e3f4a5b', N' MAT-BES-Bezeichnung '),  -- trimmed by the view
    (8, N'Wandstärke', N'Double', N'cm', 1, 1, N'Wand',                     -- a Revit category the views don't map yet
        '8a0b1c2d-3e4f-4a5b-8c6d-008e9f0a1b2c', N'BAU-GEO-Wandstärke'),
    (9, N'Breite', N'Double', N'm', 1, 1, N'Allgemeines Modell',            -- no Revit name yet, so not for Revit:
        '9e8d7c6b-5a4f-4e3d-8c2b-009a8b7c6d5e', N'  '),                     -- a blank one counts as none
    (7, N'Interne Notiz', N'String', N'', 1, 2, NULL,                       -- not for Revit
        '7d6c5b4a-3f2e-4d1c-8b0a-007f6e5d4c3b', NULL);
-- The Parameterliste's Parameter-ID and IFC Pset (Studio's AddParameterPset, P6). A blank Pset counts as none; Wandstärke has
-- neither yet.
UPDATE dbo.Parameters SET Code = N'00061', Pset = N' Bauteilinformation ' WHERE ParameterId = 61;
UPDATE dbo.Parameters SET Code = N'00140', Pset = N'  ' WHERE ParameterId = 140;
-- Revit's data types by discipline (Studio's AddRevitDataTypes, P8), a few of its rows. Only Wandstärke's Datentyp names one.
INSERT dbo.RevitDisciplines VALUES (1, N'Allgemein'), (4, N'Elektro');
INSERT dbo.RevitDataTypes VALUES (11, 1, N'Länge'), (124, 4, N'Scheinleistung');
UPDATE dbo.Parameters SET RevitDataTypeId = 11 WHERE ParameterId = 8;
INSERT dbo.ProjectObjectParameters VALUES
    (13, 69, 61, N'0.3'),
    (13, 392, 61, N'[Modeller]'),
    (13, 290, 61, N'0.5'),         -- object without a Bauteil-ID
    (13, 69, 7, N'nur intern'),    -- parameter not for Revit
    (13, 69, 9, N'0.25'),          -- parameter without a Revit name
    (1, 69, 61, N'1');             -- another project
INSERT dbo.MaterialCategories VALUES
    (1, N'MB', N'Bauteil', 1, NULL, NULL),
    (4, N'MP', N'Produkt', 0, 9999, 99);
INSERT dbo.MaterialGroups VALUES (1, N'BET', N'Beton');
INSERT dbo.RevitAppearances VALUES (1, NULL, N'Ortbeton - bewehrt');
INSERT dbo.Materials (MaterialId, Name, ProjectId, MaterialCategoryId, MaterialGroupId, MaterialNumber, RevitAppearanceId) VALUES
    (123, N'31-Beton, C35/45', 13, 1, 1, 31, 1),    -- MB-1761-01-BET-0031
    (124, N'Produkt', NULL, 4, 1, 7, NULL),         -- a global product: in no project's data
    (125, N'1-Beton', 1, 1, 1, 1, NULL),            -- another project's
    (126, N'Ohne Nummer', 13, 1, 1, NULL, NULL);    -- no number, so no full ID: in no project's data
INSERT dbo.ProjectObjects VALUES
    (13, 69, 123),
    (13, 392, 124),
    (13, 290, 123),     -- object without a Bauteil-ID
    (13, 70, 126),
    (13, 71, NULL),
    (13, 72, 125),
    (1, 69, 125);       -- another project
INSERT dbo.MaterialParameterValues VALUES
    (123, 140, 13, N'C35/45'),
    (125, 140, 1, N'C12/15');
INSERT dbo.AuditLogs VALUES
    (1, '2026-11-18T10:00:00', N'A. Tester', N'ProjectObjectParameter', N'13|69|61'),
    (2, '2026-11-18T14:28:00', N'B. Tester', N'ProjectObjectParameter', N'13|69|61'),
    (3, '2026-11-18T15:00:00', N'A. Tester', N'MaterialParameterValue', N'123|140'),
    (4, '2026-11-18T16:00:00', N'A. Tester', N'User', N'5'),
    (5, '2026-11-18T17:00:00', N'A. Tester', N'ProjectObject', N'13|69'),
    (6, '2026-11-18T18:00:00', N'B. Tester', N'ProjectObject', N'13|69');
INSERT dbo.AppSettings VALUES
    (N'ProductFilesRoot', N' \\server\PLDB\01.Datenbank\01.Daten\01.Produkt '),   -- as typed on the Settings page
    (N'MandatoryEnabled', N'true');                                               -- not one of the two paths
                                                                                  -- RevitSharedParameterFile: not stored
