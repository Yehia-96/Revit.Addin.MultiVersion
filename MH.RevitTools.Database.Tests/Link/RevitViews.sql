-- The revit views that the Revit add-in (MH.RevitTools, database link) reads: the add-in tests' copy.
--
-- Since 2026-11-19 the views live in Studio's migration AddRevitLink (ProjectsApp, Database.Data,
-- AddRevitLink.ViewBatches), which is their one source; the last one, revit.ObjectMaterials, since
-- 2026-11-24 in AddRevitObjectMaterials (its View), revit.MaterialValues since 2026-11-25 in
-- AddRevitMaterialFields (its View), and revit.StudioSettings since 2026-12-01 in
-- AddRevitStudioSettings (step 14). revit.Parameters and revit.ParameterCategories are as
-- RevitViewsNeedTheRevitName has them (Studio's step 22, 2026-12-04), revit.Parameters with the Code and Pset of
-- AddParameterPset (2026-12-05, for the IFC export's file: PARAMETER_PREFIXES.md, P6) and the Discipline and RevitDataType of
-- AddRevitDataTypes (2026-12-22, P8). This copy lets the add-in's tests build the
-- same views on stand-in tables with known rows (Link/StandInTables.sql). When a migration changes a
-- view, change it here the same way. The tests over dev MH_Database read the real views instead.
--
-- Not followed yet: revit.ObjectValues of AddObjectReinforcement and AddObjectMainProduct (Studio's steps
-- 17 and 18, 2026-11-25), which read tables of Studio's own and leave the view's columns as they are.
--
-- The add-in reads exactly the columns below, by name; extra columns are ignored. The views:
--   - build Bauteil-IDs and Material-IDs the way Studio's BauteilIds.Format and MaterialIds.Format do;
--   - take the change stamp and "who changed it, when" from AuditLogs, never its Changes column;
--   - map the dictionary's RevitCategory to Revit's BuiltInCategory names.
-- It's safe to run again: the schema is created only if missing, and CREATE OR ALTER replaces a view.
-- Schema revit is owned by dbo, so the views read dbo's tables while the add-in's role only gets rights
-- on schema revit.
IF SCHEMA_ID(N'revit') IS NULL
    EXEC (N'CREATE SCHEMA revit AUTHORIZATION dbo');
GO
CREATE OR ALTER VIEW revit.Projects AS
SELECT ProjectId, ProjectNumber, ProjectSubNumber, Name
FROM dbo.Projects;
GO
-- The dictionary's parameters that go to Revit: those with a RevitCategory and a RevitName. Guid is the
-- parameter's GUID in the master shared parameter file. RevitName is the name Revit shows: its set, group
-- and name, e.g. BAU-GEO-Dicke, and Bauteil_ID as it is. Target is Studio's; the add-in no longer reads it,
-- as a parameter goes where revit.ParameterCategories says (PARAMETER_PREFIXES.md, P4). Discipline and RevitDataType:
-- the data type the Parameterliste's Datentyp names, by Revit's German names; both NULL when it's one of the list's own (P8).
CREATE OR ALTER VIEW revit.Parameters AS
SELECT p.ParameterId,
       p.SharedParameterGuid AS Guid,
       LTRIM(RTRIM(p.RevitName)) AS RevitName,
       s.Code AS SetCode,
       g.Code AS GroupCode,
       p.Name,
       p.DataType,
       NULLIF(LTRIM(RTRIM(p.Unit)), N'') AS Unit,
       CASE WHEN LTRIM(RTRIM(p.RevitCategory)) = N'Material' THEN N'Material' ELSE N'Object' END AS Target,
       NULLIF(LTRIM(RTRIM(p.Code)), N'') AS Code,
       NULLIF(LTRIM(RTRIM(p.Pset)), N'') AS Pset,
       d.Name AS Discipline,
       t.Name AS RevitDataType
FROM dbo.Parameters p
LEFT JOIN dbo.ParameterSets s ON s.ParameterSetId = p.ParameterSetId
LEFT JOIN dbo.ParameterGroups g ON g.ParameterGroupId = p.ParameterGroupId
LEFT JOIN dbo.RevitDataTypes t ON t.RevitDataTypeId = p.RevitDataTypeId
LEFT JOIN dbo.RevitDisciplines d ON d.RevitDisciplineId = t.RevitDisciplineId
WHERE NULLIF(LTRIM(RTRIM(p.RevitCategory)), N'') IS NOT NULL
  AND NULLIF(LTRIM(RTRIM(p.RevitName)), N'') IS NOT NULL;
GO
-- Revit's own category names, so nothing depends on Revit's language. One line per category the
-- dictionary uses; a parameter whose category isn't listed gets no row, and the add-in reports it.
-- Only parameters with a RevitName, as in revit.Parameters.
CREATE OR ALTER VIEW revit.ParameterCategories AS
SELECT p.ParameterId, c.Category
FROM dbo.Parameters p
JOIN (VALUES (N'Allgemeines Modell', N'OST_GenericModel'),
             (N'Material', N'OST_Materials')) AS c (RevitCategory, Category)
    ON c.RevitCategory = LTRIM(RTRIM(p.RevitCategory))
WHERE NULLIF(LTRIM(RTRIM(p.RevitName)), N'') IS NOT NULL;
GO
-- One value of one parameter on one object of a project, keyed by the object's Bauteil-ID: Studio's
-- BauteilIds.Format from the object's catalog entry (category code, Bauteilnummer in four digits,
-- Bauteilunternummer in two). Objects without all three are left out, as Studio shows no ID for them.
-- ChangedAtUtc and ChangedBy: the newest history row for that value.
CREATE OR ALTER VIEW revit.ObjectValues AS
SELECT v.ProjectId,
       id.BauteilId,
       v.ParameterId,
       v.Value,
       h.OccurredAtUtc AS ChangedAtUtc,
       h.UserDisplay AS ChangedBy
FROM dbo.ProjectObjectParameters v
JOIN dbo.Objects o ON o.ObjectEntityId = v.ObjectEntityId
LEFT JOIN dbo.ComponentCategories cc ON cc.ComponentCategoryId = o.ComponentCategoryId
CROSS APPLY (SELECT UPPER(NULLIF(LTRIM(RTRIM(cc.Code)), N'')) + N'-' + FORMAT(o.BauteilNummer, '0000')
                    + N'-' + FORMAT(o.BauteilUnterNummer, '00') AS BauteilId) id
JOIN revit.Parameters rp ON rp.ParameterId = v.ParameterId
OUTER APPLY (SELECT TOP (1) a.OccurredAtUtc, a.UserDisplay
             FROM dbo.AuditLogs a
             WHERE a.EntityName = N'ProjectObjectParameter'
               AND a.EntityKey = CONCAT(v.ProjectId, N'|', v.ObjectEntityId, N'|', v.ParameterId)
             ORDER BY a.AuditLogId DESC) h
WHERE id.BauteilId IS NOT NULL;
GO
-- A project's own materials, keyed by Studio's MaterialIds.Format: category code; the project's number
-- and sub-number (a global category's placeholders instead); group code; material number. E.g.
-- MB-1761-01-BET-0031. Global materials (the MP products) belong to no project and aren't listed.
-- MaterialKey only links MaterialValues below; the add-in ignores it.
CREATE OR ALTER VIEW revit.Materials AS
SELECT m.ProjectId,
       id.MaterialId,
       m.Name AS MaterialName,
       mg.Code AS MaterialGroupCode,
       mg.Name AS MaterialGroup,
       ra.SurfacePattern,
       ra.CutPattern,
       m.MaterialId AS MaterialKey
FROM dbo.Materials m
JOIN dbo.Projects pr ON pr.ProjectId = m.ProjectId
JOIN dbo.MaterialCategories mc ON mc.MaterialCategoryId = m.MaterialCategoryId
JOIN dbo.MaterialGroups mg ON mg.MaterialGroupId = m.MaterialGroupId
LEFT JOIN dbo.RevitAppearances ra ON ra.RevitAppearanceId = m.RevitAppearanceId
CROSS APPLY (SELECT UPPER(LTRIM(RTRIM(mc.Code)))
                    + N'-' + FORMAT(CASE WHEN mc.IsProjectSpecific = 1 THEN pr.ProjectNumber ELSE mc.CodeProjectNumber END, '0000')
                    + N'-' + FORMAT(CASE WHEN mc.IsProjectSpecific = 1 THEN pr.ProjectSubNumber ELSE mc.CodeProjectSubNumber END, '00')
                    + N'-' + UPPER(LTRIM(RTRIM(mg.Code))) + N'-' + FORMAT(m.MaterialNumber, '0000') AS MaterialId) id
WHERE id.MaterialId IS NOT NULL;
GO
-- One value of one parameter on one material of a project. First the values of the material's group,
-- then its own fields: the codes as they stand in the Material-ID, everything else as it is stored (Note
-- with its line breaks), the numbers plain. A blank field has no row. The parameters of the own fields are
-- found by their number, and for those only the own field counts. Who/when of a field: the newest history
-- row of the Material. The global materials stay out, as revit.Materials has only a project's own.
CREATE OR ALTER VIEW revit.MaterialValues AS
SELECT mat.ProjectId,
       mat.MaterialId,
       v.ParameterId,
       v.Value,
       h.OccurredAtUtc AS ChangedAtUtc,
       h.UserDisplay AS ChangedBy
FROM dbo.MaterialParameterValues v
JOIN revit.Materials mat ON mat.MaterialKey = v.MaterialId
JOIN revit.Parameters rp ON rp.ParameterId = v.ParameterId
JOIN dbo.Parameters p ON p.ParameterId = v.ParameterId
OUTER APPLY (SELECT TOP (1) a.OccurredAtUtc, a.UserDisplay
             FROM dbo.AuditLogs a
             WHERE a.EntityName = N'MaterialParameterValue'
               AND a.EntityKey = CONCAT(v.MaterialId, N'|', v.ParameterId)
             ORDER BY a.AuditLogId DESC) h
WHERE ISNULL(p.Code, N'') NOT IN (N'00031', N'00032', N'00033', N'00036', N'00037', N'00038',
                                  N'00039', N'00040', N'00041', N'00042', N'00043', N'00044')
UNION ALL
SELECT mat.ProjectId,
       mat.MaterialId,
       rp.ParameterId,
       f.Value,
       h.OccurredAtUtc,
       h.UserDisplay
FROM revit.Materials mat
JOIN dbo.Materials m ON m.MaterialId = mat.MaterialKey
JOIN dbo.MaterialCategories mc ON mc.MaterialCategoryId = m.MaterialCategoryId
OUTER APPLY (SELECT TOP (1) a.OccurredAtUtc, a.UserDisplay
             FROM dbo.AuditLogs a
             WHERE a.EntityName = N'Material'
               AND a.EntityKey = CAST(m.MaterialId AS nvarchar(20))
             ORDER BY a.AuditLogId DESC) h
CROSS APPLY (VALUES (N'00031', mat.MaterialId),
                    (N'00032', UPPER(LTRIM(RTRIM(mc.Code)))),
                    (N'00033', mc.Name),
                    (N'00036', UPPER(LTRIM(RTRIM(mat.MaterialGroupCode)))),
                    (N'00037', mat.MaterialGroup),
                    (N'00038', CAST(m.MaterialNumber AS nvarchar(20))),
                    (N'00039', CAST(m.LegacyNumber AS nvarchar(20))),
                    (N'00040', m.Name),
                    (N'00041', m.AlternativeName),
                    (N'00042', m.Designation),
                    (N'00043', m.Note),
                    (N'00044', m.Norm)) f (Code, Value)
JOIN dbo.Parameters p ON p.Code = f.Code
JOIN revit.Parameters rp ON rp.ParameterId = p.ParameterId
WHERE DATALENGTH(LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(f.Value, NCHAR(9), N' '), NCHAR(10), N' '), NCHAR(13), N' ')))) > 0;
GO
-- The change stamp. Studio adds a history row with every change it saves, so the number of rows moves
-- with every committed change, whatever order transactions commit in; the newest id alone could miss
-- one that committed late. Logins and settings don't touch anything the link reads and are left out.
-- One stamp for all projects: it only tells the add-in when to read again.
CREATE OR ALTER VIEW revit.ProjectStamps AS
SELECT p.ProjectId,
       (SELECT CAST(COUNT_BIG(a.AuditLogId) * CAST(4294967296 AS bigint)
                    + ISNULL(MAX(a.AuditLogId), 0) % CAST(4294967296 AS bigint) AS bigint)
        FROM dbo.AuditLogs a
        WHERE a.EntityName NOT IN (N'User', N'AppSetting')) AS Stamp
FROM dbo.Projects p;
GO
-- One row per object of a project that has a material: the project's own or a global one,
-- which revit.Materials leaves out. Objects without a Bauteil-ID are left out, as in
-- revit.ObjectValues; two objects with one Bauteil-ID are two rows. The Material-ID is built
-- as in revit.Materials (the project is the material's), and is NULL where a part is missing.
-- Who/when: the newest history row of the ProjectObject, whose one value is its material.
CREATE OR ALTER VIEW revit.ObjectMaterials AS
SELECT po.ProjectId,
       oid.BauteilId,
       mid.MaterialId,
       m.Name AS MaterialName,
       h.OccurredAtUtc AS ChangedAtUtc,
       h.UserDisplay AS ChangedBy
FROM dbo.ProjectObjects po
JOIN dbo.Materials m ON m.MaterialId = po.MaterialId
JOIN dbo.Objects o ON o.ObjectEntityId = po.ObjectEntityId
LEFT JOIN dbo.ComponentCategories cc ON cc.ComponentCategoryId = o.ComponentCategoryId
LEFT JOIN dbo.Projects pr ON pr.ProjectId = m.ProjectId
LEFT JOIN dbo.MaterialCategories mc ON mc.MaterialCategoryId = m.MaterialCategoryId
LEFT JOIN dbo.MaterialGroups mg ON mg.MaterialGroupId = m.MaterialGroupId
CROSS APPLY (SELECT UPPER(NULLIF(LTRIM(RTRIM(cc.Code)), N'')) + N'-' + FORMAT(o.BauteilNummer, '0000')
                    + N'-' + FORMAT(o.BauteilUnterNummer, '00') AS BauteilId) oid
CROSS APPLY (SELECT UPPER(LTRIM(RTRIM(mc.Code)))
                    + N'-' + FORMAT(CASE WHEN mc.IsProjectSpecific = 1 THEN pr.ProjectNumber ELSE mc.CodeProjectNumber END, '0000')
                    + N'-' + FORMAT(CASE WHEN mc.IsProjectSpecific = 1 THEN pr.ProjectSubNumber ELSE mc.CodeProjectSubNumber END, '00')
                    + N'-' + UPPER(LTRIM(RTRIM(mg.Code))) + N'-' + FORMAT(m.MaterialNumber, '0000') AS MaterialId) mid
OUTER APPLY (SELECT TOP (1) a.OccurredAtUtc, a.UserDisplay
             FROM dbo.AuditLogs a
             WHERE a.EntityName = N'ProjectObject'
               AND a.EntityKey = CONCAT(po.ProjectId, N'|', po.ObjectEntityId)
             ORDER BY a.AuditLogId DESC) h
WHERE oid.BauteilId IS NOT NULL;
GO
-- Step 14: the two paths of Studio's Settings page (Administration → Settings), so the add-in follows them. Always
-- one row; a path is NULL when it isn't stored, and the add-in then takes Studio's default, as Studio does. As
-- stored, untrimmed. No other key of dbo.AppSettings.
CREATE OR ALTER VIEW revit.StudioSettings AS
SELECT (SELECT s.[Value] FROM dbo.AppSettings s WHERE s.[Key] = N'ProductFilesRoot') AS ProductFilesRoot,
       (SELECT s.[Value] FROM dbo.AppSettings s WHERE s.[Key] = N'RevitSharedParameterFile') AS RevitSharedParameterFile;
GO
