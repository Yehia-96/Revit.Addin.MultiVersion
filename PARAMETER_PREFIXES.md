# Prefixed parameter names and IFC Psets

**Status (2027-01-02):** planned and OK'd by Yehia. P1 built and reviewed; P2 and P3 built, reviewed, walked and committed
(4cf6c0e). P2c, the IFC session's A1 and A2; P2b, the other tools' names; and P2d, Bauteil_ID in place of the Bauteilnummer in
Hide Elements and the Einbauteile table: built, reviewed, walked on 2026-12-04 and committed. P4 (the link by categories, with
P4b's old-names hint), P4c (Delete old parameters, the families' too, with their guard) and P6 (the IFC's Pset file from the
database, with the pane's list of changed property sets): walked and committed on 2026-12-08 (6897f9b). The list's Done button,
and P7 (every parameter of the Objektdatenbank on every matched element): built and installed on 2026-12-08, and committed the
same day with DATABASE_LINK.md's link by the model's name (863116d); walked on 2026-12-19. P8 (each parameter's data type and
discipline as Revit has them, from the list's Datentyp and a new column Disziplin) built on 2026-12-19, redesigned by Yehia the
same day and rebuilt by 2026-12-22, with everything as before for a workbook without them. In the walk that day Revit couldn't open
a file with all its data types in it, so a guard against that was built, and P8 walked with it and committed, all on 2026-12-22
(bb3ce36). The database link's part of P8 was built, installed in 2027 and committed the same day (DATABASE_LINK.md, step 17), and
walked on 2026-12-26. The Pset and "database only" parts also wait for the manager's updated Planungsdatenbank, with the columns under
"The workbook". The release (P5) is being prepared since 2027-01-02, with the database link hidden.
Three sessions take part, each told by Yehia:
- this one: the add-in, its Excel import in 2024, 2026 and 2027, and the database link in 2027;
- the database session: Studio and MH_Database;
- the IFC custom export session: its source is in the `MH.IfcCustomExport.*` projects of the ProjectsApp repository
  (`C:\Yehia\Database_parameters\VisualStudio\Database_Creator\ProjectsApp`; `C:\Yehia\ProjectsApps\MH.IfcCustomExport` holds its
  release packages only), and its plan, its reply to this one, is `MH.IfcCustomExport.RevitAddin\Documentation\MH-PSETS.md` there.

## Why

Some parameters share a name. On Allgemeines Modell: Ordner and link five times each, Firmen-ID three times, Gewerk-ID, Typ,
Beschreibung, Aktualität, Projekt-ID, Straße and Ort twice each. On Material: Kategorie twice. Revit can't keep two parameters
of one name apart on one category: the Properties palette, schedules, filters and the IFC all go by the name, and a different
data type doesn't help.

Today two ways work around it, each with a suffix: the Excel import names a repeated column "Beschreibung (Bauteilinformation)",
and Studio names some "Bezeichnung (Material)". The prefixes replace both with one rule, and the IFC gets the plain names back
through Psets.

## Decided on 2026-12-02 (Yehia's answers)

1. Every parameter's Revit name is `<Pset-ID>-<Parametergruppen-ID>-<Parametername>`, e.g. `BAU-GEO-Dicke`: the Parameterliste's
   Revit "Parametername" column. All 116 rows of today's workbook follow it.
2. The parameters are made from the Parameterliste worksheet, by Studio (its dictionary and the master shared parameter file) and
   by the add-in's Excel import. Later only by the database and its link.
3. New GUIDs. A model's parameters with the old names are replaced by the prefixed ones, not kept beside them. Yehia wants to try
   renaming as well as removing and adding (see "Renaming isn't possible").
4. Two rows with the same Revit name are one parameter, until the manager says otherwise: `IDE-KAT-Status_ID` (Nr 1 and 76) and
   `IDE-KAT-Adresse-ID` (Nr 59 and 63).
5. Same name, other data type: none in today's list; the manager expects some. The prefixes keep them apart as long as the
   prefixed names differ.
6. Each parameter is in one Pset at most. In a Pset a name appears once: where names repeat, the Pset is split by group, e.g.
   "Produktinformation – Zulassung".
7. The IFC gets only Psets, with the names without the prefix. No Revit schedules (Bauteillisten) for this.
8. The category column is the Revit category: Allgemeines Modell, Material, later others such as doors. Another column gives the
   Pset.
9. "Database only" parameters are never made in Revit and never go into the IFC.
10. The Excel import (released as 5.3.x for 2024, 2026 and 2027) switches to the prefixed names and replaces the old parameters in
    a model.

## Decided later on 2026-12-02 (Yehia's answers to the plan)

11. **GUIDs are made from the name** (under "GUIDs"). Studio and the Excel import give a parameter the same GUID without either
    reading the other.
12. **The Excel import stops asking for a shared parameter file.** It writes its own from the Parameterliste into
    `%LOCALAPPDATA%\MH\RevitTools\` and puts the user's own setting back afterwards, as Check parameters does with the master file.
    If it can't find the file it made before, it says so and offers to make a new one. That gives the same parameters, as the GUIDs
    come from the names. (A picked file could hold the prefixed names with other GUIDs, and models would then disagree.)
13. **The older Material-Bauteilliste stays as it is:** not retired and not changed. It keeps its plain names and finds elements by
    Bauteilnummer.
14. **Converting deletes the old parameters with their values.** The import writes the values back from the workbook (Yehia: "we
    have the values being read and imported from the onjectdatenbank anyway"). A value typed by hand where the workbook's cell is
    blank goes for good: the import never writes a blank cell.
15. **Bauteil_ID stays as it is** (Yehia: "The only parameter you can leave as is is the Bauteil_ID without even a prefix and
    without deleting, because there will never be the case that we have a duplicate of it").
    - Its Revit name stays `Bauteil_ID` in every tool: the one parameter without a prefix.
    - A model's Bauteil_ID is never deleted, replaced or renamed. Converting leaves it, and Check parameters never offers to replace
      it. (The modellers type it in, and it's how the import finds each element and assigns its material.)
    - Every tool finds it by its name, whatever its GUID, so models keep theirs. A new one gets the rule's GUID for `Bauteil_ID`.
    - The Parameterliste's column N says `IDE-KAT-Bauteil_ID` for it today; the manager writes `Bauteil_ID` there. Until then the
      add-in lists that row.

**Recommended to the manager** (Yehia asked whether three new columns are the right approach): two of them exist already; see "The
workbook".

## Renaming isn't possible

Revit doesn't rename a shared parameter. Revit 2027's API says so for families ("RenameParameter … is invalid for Shared
Parameters"), and a model has no rename for one at all. The closest there is:
- **In a family:** `FamilyManager.ReplaceParameter`, twice: the shared parameter becomes a family parameter, then the prefixed
  shared one. Revit moves its formulas and labels along, and the family's own values stay.
- **In a model:** the prefixed parameter is added on the same categories, the values are copied element by element, and the old
  one is removed. Schedules lose its column and view filters their rule, unless the add-in moves those to the new parameter.

Yehia chose deleting (decision 14), so nothing is renamed or replaced in place, and renaming isn't tried.

## The rules every tool keeps

The contract between the three sessions.

### Names
- The Revit name is `<Pset-ID>-<Parametergruppen-ID>-<Parametername>` from the row, except `Bauteil_ID`, which keeps its plain name
  (decision 15). The sheet's Revit "Parametername" column must say the same; where it doesn't, the row is wrong.
- The IFC shows the plain Parametername.
- Rows with one Revit name are one parameter when all else that counts agrees (data type, unit, category, Pset, Revit or database
  only). Otherwise the list is wrong there.

### GUIDs
- A parameter's GUID is made from its Revit name: a name-based UUID, version 5 (SHA-1, RFC 9562), in MH's namespace
  `a1954e5b-cfc2-407e-8091-8d7479c4e753`. It was made on 2026-12-02 and never changes.
- The name as it's hashed: the Revit name from the sheet, without spaces at either end, in Unicode's composed form (NFC), as UTF-8,
  with its case as written.
- Written in lower case, `xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx`, as Revit writes it in a shared parameter file.
- Every tool's tests check these:

  | Revit name | GUID |
  |---|---|
  | `IDE-KAT-Bauteil_ID` | `36bfd310-9565-5201-8be1-edfdd05656c6` |
  | `IDE-KAT-Status_ID` | `64523a21-483e-5aab-b710-46fe26bfb9e9` |
  | `BAU-GEO-Dicke` | `30e2099e-430f-5c4a-920f-5f4562347aab` |
  | `BAU-SPE-Betonstahl Güte` | `baaa0722-9f61-5b58-bf03-0708792f1b0d` |
  | `PER-KAT-Straße` | `e045fd33-0369-5a0c-b92f-8b2f12fba20d` |
  | `Bauteil_ID` | `1efa5ed2-da86-565e-80b2-005624701028` |

  `IDE-KAT-Bauteil_ID` isn't a Revit name any more (decision 15); it stays as a test value.

  And the method itself: the DNS namespace `6ba7b810-9dad-11d1-80b4-00c04fd430c8` with `python.org` gives
  `886313e1-3b8a-5372-9b90-0c9aee199e5d`.
- In .NET, `Guid.ToByteArray()` and `new Guid(byte[])` hold the first three parts in reverse byte order: they're turned around
  before hashing and before the GUID is built. The test GUIDs catch a mistake there.
- What follows:
  - The same name has the same GUID in every model and every database, dev and office alike.
  - A model set up by the Excel import is ready for the link, with nothing to replace.
  - A parameter whose name changes is a new parameter.
  - **A parameter's data type never changes under the same name.** Revit can't change a shared parameter's type, and old and new
    would share a GUID. A new type takes a new name. The tools check it: a model whose parameter has the GUID but another type gets
    a message, not a change.

### Data types and units
- From the Revit "Datentyp" and "Einheit" columns (O and P), as the import maps them today: `[string]`, `[date]` and `[gpx]` text,
  `[integer]` integer, `[boolean]` yes/no, `[url]` URL; `[double]` number, or by its unit length (`[m]`, `[mm]`, `[cm]`), area
  (`[m²]`, `[m2]`), volume (`[m³]`, `[m3]`) or angle (`[°]`, `[grad]`). Studio's master file maps them the same way, from O and P
  since 2026-12-05, and leaves a row out where O is empty or unknown, as the import does.
- Today's list has only `[-]` and `[m]`, and its database columns (I and K) say the same as O and P in every row. Where they
  differ, the row is wrong; Revit goes by O and P.

### Categories
- Revit's German names, as the column has them today: Allgemeines Modell (90 rows) and Material (26). Each tool knows them as
  Revit's own categories (`OST_GenericModel`, `OST_Materials`; doors would be `OST_Doors`). A name a tool doesn't know is an error
  there, so a new one is added to every tool before the list uses it.
- If a parameter ever goes on more than one category, the cell lists them with `;` between.

### Psets
- One Pset per parameter at most. Empty: not in the IFC.
- In a Pset each plain name appears once. A list that breaks this is wrong there.
- No name starting with `Pset_`: that's buildingSMART's, for the standard sets.

### Database only
- Kept only in Studio: not in the master shared parameter file, not in the `revit` views, never made by the Excel import, never in
  the IFC, and without a Pset.

## The workbook

The Parameterliste today: header row "Parameterinfo:" (row 4), and above it "Zusatzinfo:" says "Datenbank" or "Revit" per column.
- B Prameter-ID (the Nr), C Pset-ID, D Parameterset, E Parametergruppen-ID, F Parametergruppe, G Parametername, H Input obligat,
  I Datentyp, J Datenformat, K Einheit, L Wertvorgaben;
- under "Revit": M Kategorie, N Parametername, O Datentyp, P Einheit, Q "Parameterset, Pset, Bauteilliste".

The manager plans three more: the Pset, Revit and database or database only, and the category. **Recommended:**
- **The category is column M.** That's what it holds today.
- **The Pset is column Q.** Its title names the three choices, and Pset is now the one chosen. It holds the Parameterset today;
  filled with each parameter's Pset, split by group where names repeat, it's the Pset column.
- **One new column:** Revit and database, or database only, e.g. "Revit + Datenbank" / "nur Datenbank".
- All three as drop-down lists (Excel's data validation), so every value is written alike.
- The tools find a column by its title, so the titles are part of the contract: the manager says so before renaming one.

Today's values in Q: IDentifier 19, Produktinformation 26, Material 24, Bauteilinformation 23, Personen 6, Adresse 6, Firma 4,
Projekt 3, Status 3, Gewerke 1, Revit 1. Ordner and link would be in Produktinformation five times each and Kategorie in Material
twice: those are the ones to split by group.

## What changes in the add-in

### The Excel import (2024, 2026, 2027)
- It reads the Parameterliste: new code without Revit, so it's under tests, shared source in the three years. It finds the sheet by
  its name and the columns by their titles; the Revit block's by the "Revit" above them, as Parametername, Datentyp and Einheit are
  there twice.
- It makes the parameters with the prefixed names and the GUIDs from the rule, in its own shared parameter file (decision 12).
  The palette groups stay as today, by group code.
- Materials too: the Materials button reads the Materialdatenbank as today (makes the project's materials, writes their parameters,
  assigns them to objects, sets the fill patterns), with the prefixed names. It finds materials by their names, not by a parameter.
- It leaves out "database only" rows and lists rows that break a rule; the rest goes on.
- Values: each column of the Objektdatenbank and the Materialdatenbank goes to the parameter its own Pset-ID, Parametergruppen-ID and
  Parametername rows name. A column that isn't in the Parameterliste is listed and left out.
- Where parameters go stays as it is: into the families of matched family instances, onto the categories of other matched elements,
  and onto materials. Since P7 a matched element gets every parameter of the Objektdatenbank, not only those its row has a value
  for.
- The names the code has written in switch to the prefixed ones ("Names written into the code").
- On a model with old names it offers to convert it (next) before it adds anything.

### Converting a model
- **What's old:** the names 5.3.x gave. That's the plain Parametername, or, where a sheet has a name twice, the name with its
  Parameterset (and group) in brackets: "Beschreibung (Bauteilinformation)", "Bezeichnung (Revit)", "Kategorie (Material / Boden)".
  Studio's master file has names of that kind too ("Bezeichnung (Material)"). The import works the old names out from the same
  workbook, column by column, so each old name has exactly one prefixed parameter: the one of its column. Models set up from
  Studio's master file exist only on dev: they're converted the same way where the names match, or set up again.
- Only shared parameters of those names, among the model's parameters and in families the model has loaded. Revit's own (Dicke and
  Typ are Revit's names too, in German) and parameters that aren't shared are never touched.
- An old name that no column of the workbook gives (a column removed since, say) is listed and left alone.
- Bauteil_ID is left as it is (decision 15). The other old parameters are deleted, values and all: the model's own, and in each
  family that has them the family's, after which the family is loaded back.
- Where Revit would delete other elements with a parameter, they're listed first, as Replace in Check parameters does today.
- Schedules lose the old columns and view filters their rules, as with Replace today. The add-in moves them to the new parameters
  where Revit lets it (tried when it's built) and lists the rest. Tags show the new parameters once their tag families have them.
- It asks first, naming what it deletes, and says to import all rows once afterwards so every value comes back.
- Only the Planungsdatenbank import offers it, so a model on the Material-Bauteilliste isn't touched.
- In a workshared model it needs every element it changes; it says which ones others hold.
- The link's Check parameters doesn't convert: it points to the import (Yehia, 2026-12-05). Since P4c it can delete the model's
  old parameters, and the families' too (Yehia, 2026-12-05: "Please make it so it deletes also family parameters"); then its Add
  puts the new ones in and Apply fills them where the database has the elements.

### The database link (2027)
- It finds parameters by GUID, so it follows once Studio writes the new names and GUIDs. Nothing changes there.
- Check parameters: on a model with old names the prefixed ones show as Missing, and the old ones match nothing. It doesn't
  convert (Yehia, 2026-12-05: "Then add the hint and leave the import to excel"): a hint over the list names the old names it
  finds and points to the Excel import. Built in P4. A button beside the hint deletes them, the way Replace deletes its old ones
  (Yehia, 2026-12-05: "it jsut needs to know that Typ is an old parameter"), and then the families' (Yehia, 2026-12-05: "Please
  make it so it deletes also family parameters"). Built in P4c.
- Bauteil_ID counts as there by its name, whatever its GUID, and is never offered for Replace (decision 15). Built in P4. Before
  it, Check parameters compared it by GUID like any other: since Studio's migration gave dev's Bauteil_ID the rule's GUID
  (2026-12-04), a dev model set up from the old master file showed its Bauteil_ID with another GUID, and Replace would have
  deleted it with its values.
- A parameter goes on elements, materials or both by its categories in `revit.ParameterCategories` (Material: on materials; any
  other: on elements), no longer by `revit.Parameters`' Target, which holds one (the database session's question 3,
  2026-12-04). Built in P4; Studio can drop Target once P4 is installed (`DATABASE_LINK.md`, "Needs from the database", item 9).
- The tests' copy of the views (`RevitViews.sql`, the stand-in tables) follows whatever Studio's migration changes. Studio's
  `20261204185038_RevitViewsNeedTheRevitName` (2026-12-04) has `revit.Parameters` and `revit.ParameterCategories` take only a
  parameter with a Revit name (`NULLIF(LTRIM(RTRIM(p.RevitName)), N'') IS NOT NULL`), its RevitName trimmed: the copy has
  both since P4.
- Compare with Excel compares by the prefixed names on both sides.
- **The IFC's Pset file from the database** (Yehia, 2026-12-05: "we will use the Psets in the excel currently avaloibale and we will
  want the link to apply that change so that the ifc session can read from it in the future"). Studio has the Pset in
  `revit.Parameters` since 2026-12-05. Yehia wants the IFC export to choose the source (2026-12-05: "there should be two
  checkboxes, one is always ticked, one of the checkboxes selects the Pset creation from excel and the other selects the Pset
  creation from the database"), and asked whether the link or the IFC export should make the database's Psets. Recommended: the
  link, with the import's writer (P2c), into a file of its own, `MH IFC Psets (database).txt` beside the import's
  `MH IFC Psets.txt`; the export only chooses which file to read, and needs no database connection. Step P6, built on 2026-12-05
  (Yehia: "Build both now"), as under "P6: what's built".

### Names written into the code
They switch, from one list in each year's code. For the tools of P2b that list is `PrefixedNames`: a tool reads the prefixed name
first, then the plain one a model from the Material-Bauteilliste or 5.3.x has, and takes the first that gives a value.

| Today | Prefixed | Used by |
|---|---|---|
| Bauteil_ID | stays `Bauteil_ID`, also read as `Bauteil-ID` (decision 15) | matching elements to rows (ElementKey), the link; since P2d Show by ID and the Einbauteile table, by it |
| Bauteilnummer | BAU-KAT-Bauteilnummer, else Bauteilnummer | Show by ID and the Einbauteile table, for an element without a Bauteil_ID (P2d). The Material-Bauteilliste's own matching keeps the plain name (decision 13). |
| Material-ID | IDE-KAT-Material-ID | materials |
| Materialname, Materialgruppe | MAT-BES-Materialname, MAT-KAT-Materialgruppe | materials |
| Oberfläche-Ansicht_ID, Oberfläche-Schnitt_ID | IDE-DAR-Oberfläche-Ansicht_ID, IDE-DAR-Oberfläche-Schnitt_ID | fill patterns |
| Bauteil, Ort | BAU-KAT-Bauteil, BAU-ORT-Ort, each else the plain name | Show by ID |
| Bauteilgruppe, Bauteil, Teilelement | BAU-KAT-Bauteilgruppe, BAU-KAT-Bauteil, BAU-KAT-Teilelement, each else the plain name | the Einbauteile table |
| Typ, Beschreibung, Norm | PRI-BES-Typ, PRI-BES-Beschreibung, PRI-BES-Produktnorm, each else the plain name | the Einbauteile table |
| Norm, Bewehrung, Beton… | stay plain | the tools that remove parameters of those names (below) |

The library's own (the change list, Compare with Excel) are gone through one by one when built; some are only examples in texts.

**The Einbauteile table is no Revit schedule.** It's the ribbon's Tabelle erstellen, in the add-in since before 5.3: a list of the
active view's elements, drawn as a drafting view, an Excel file or a PDF. The IFC gets Psets only (decision 7), and nothing here
makes a Revit schedule; P2b only keeps the table working with the new names. (This plan called it "the schedule" until
2026-12-04, which wasn't the right word.)

**Typ, Beschreibung and Norm in the Einbauteile table are the product's.** BAU-SPE was proposed first and OK'd (Yehia,
2026-12-04: "Go with your recommended"), on the belief that the product's columns weren't on the Objektdatenbank. They are, from
PRI-BES-Produktbezeichnung to PRI-BES-Produktnorm. The workbook's one row to go by is its first, BT-1101-01 (Yehia, 2026-12-04:
"Don't look at ET-3333-01, I added some rows randomly, only rely on the first added row, the BT-1101-01"); it has its
Beschreibung, `bes`, in PRI-BES-Beschreibung and `-` in BAU-SPE-Beschreibung. BAU-SPE-Typ and BAU-SPE-Norm are in the
Parameterliste (Nr 117 and 118), but no data sheet has a column for them, so the import never makes them. (An earlier version of
this paragraph went by ET-3333-01's `[ET]` cells, a row added at random.) The plain Typ is Revit's own in German, the element's
type, which is what the table showed until now; it stays the fallback. The walk showed BT-1101-01's Beschreibung as `bes`, and
Yehia found everything fine (2026-12-04); another choice would be one line in `PrefixedNames`.

**Populate DB Parameters** (2024 and 2026 only) reads the plain `Bauteil`, not the Bauteilnummer. It's the old prototype, deleted
from 2027 and otherwise ignored (DATABASE_LINK.md, 2026-11-19), so it isn't changed.

**The tools that remove parameters keep the plain names.** The Remove button of Add Parameters to Families takes a family's own
`Norm` out of every family (`FamilyNormParameterHelper`), and `ParameterCategoryUnassigner` lists `Beton_Festigkeitsklasse`,
`Beton_Mat-Nr.`, `Betonstahl_Güte`, `Betonstahl_Mat-Nr.`, `Bewehrung`, `Norm` and `a` to unbind or remove. With the prefixed names
they would remove the import's own parameters, values and all, which they were never for. `ParameterCategoryUnassigner` runs
nowhere anyway: its window (`ParameterRemoval`) is never opened.

**Not changed, as nothing runs them:** Change Unique (on no ribbon); `UpdateNewlyAdded.ApplyChanges` and
`CleanUp.RemoveEmptyParameters` (never called; both the Material-Bauteilliste's, by the Bauteilnummer); `ElementUpdater` (never
registered; it looks for a `Bauteilnummer1`).

## Steps (this session)

Each starts on Yehia's word and is done once he has walked it (P1 has only tests to show). The manager's workbook isn't needed to
start: today's has everything but the "database only" column, which comes in when it's there.

- **P1. The rules in code** (shared source in the three years, under tests; no Revit, nothing installed): reading the
  Parameterliste, the GUID rule with its test GUIDs, the checks.
- **P2. The import makes prefixed parameters** (the three years, walked in 2027): from the Parameterliste, in its own shared
  parameter file, values by the prefixed names, materials too, the written-in names switched. Walk: on a model without old names,
  the import makes the prefixed parameters with the rule's GUIDs and fills them.
- **P2b. The other tools' names** (the three years, walked in 2027): Show by ID and the Einbauteile table read the prefixed
  names, then the plain ones ("Names written into the code"), and the table's rows added from Excel go by their Bauteilnummer.
  The tools that remove parameters and the code nothing runs stay as they are (planned 2026-12-02 for Change Unique, Update newly
  added, Clean up, the Norm remover and ParameterCategoryUnassigner too; dropped 2026-12-04, as above). Split off P2 to keep it
  small (2026-12-02).
- **P2c. The IFC export's file and dates** (the three years, walked in 2027; before P2b, Yehia 2026-12-03: "Go ahead do them
  now"): the IFC session's A1 and A2, its questions to this session in `MH-PSETS.md` (7).
  - A1: each time the import reads a Planungsdatenbank, it writes `%LOCALAPPDATA%\MH\RevitTools\MH IFC Psets.txt` from the
    Parameterliste, as `MH-PSETS.md` (2 and 3) asks: Revit's format for user-defined property sets, a block per Pset and side
    (IfcElement, or IfcMaterial for the Kategorie Material), and a line per parameter with its plain name, its IFC type and its
    Revit name. The IFC export reads it to make its property sets; without it, it makes none.
  - A2: a date Excel holds as a date is read as `2027-03-31`, the form an IFC date has, on a PC of any language.
- **P2d. Bauteil_ID picks the elements** (the three years, walked in 2027; Yehia, 2026-12-04: "can you replace any feature we
  have that uses Bauteilnummer as the unique is with Bauteil_ID?"): Hide Elements and the Einbauteile table go by the Bauteil_ID
  where they went by the Bauteilnummer. Planned under "P2d: the plan"; built 2026-12-04 (Yehia: "Build P2d if P2c is built, do
  1a"), as under "P2d: what's built".
- **P3. Converting a model** (the three years, walked in 2027 on a copy of a real model): the old parameters deleted, Bauteil_ID
  left as it is, then the import fills the new ones.
- **P4. The link** (2027, `database-link`): Check parameters points to the import where a model has old names, and finds
  Bauteil_ID by its name; a parameter's place by its categories; the library's names; the tests' views, once Studio's change is
  in dev. Built on 2026-12-05 (Yehia: "Proceed with P4."), as under "P4: what's built". Converting stays with the Excel import
  (Yehia, 2026-12-05).
- **P4c. The link deletes the old names** (2027, `database-link`): Check parameters deletes the model's project parameters with
  5.3.x's names through Replace's steps, step 16's list included, so step 16 can be walked on a real model. Built on 2026-12-05
  (Yehia: "Yes, build it"), as under "P4c: what's built". The families' too, built the same day (Yehia: "Build both now"), as
  under "P4c: families too".
- **P6. The link writes the IFC's file** (2027, once `revit.Parameters` has the Pset in dev; asked of the database session on
  2026-12-05, `DATABASE_LINK.md`, "Needs from the database", item 10): with the writer the import uses (`IfcPsetFile`), from the
  database's parameters, their categories and Psets, at each full read of the database, and only when the file would change.
  Planned and built on Yehia's word once the column is in dev. The column is in dev since 2026-12-05, with the Parameter-ID as
  `Code`: the rows are read in `Code` order, the sheet's, so a clash keeps the same row as the Excel's file. The file is
  `MH IFC Psets (database).txt`, and the IFC export gets a tick box per source (the prompt of 2026-12-05). Built on 2026-12-05
  (Yehia: "Build both now"), as under "P6: what's built".
- **P7. Every parameter on every element** (the three years, walked in 2027; Yehia, 2026-12-08: "Yes make it add all the
  parameters, just that it doesn't overwrite values if it is empty in excel or has the [Modeller] indication"): a
  Planungsdatenbank's matched element gets every parameter of the Objektdatenbank, whether its row has a value for it or not;
  the values stay the row's. It was "Empty cells make no parameter" under "Open" (found 2026-12-03). Built on 2026-12-08, as
  under "P7: what's built"; installed and committed the same day, walked on 2026-12-19.
- **P8. Revit's data type and discipline from the list** (Yehia, 2026-12-19: "…can you check?"): the list's Datentyp can name one of
  Revit's data types (`Apparent Power`, `Länge`) and a new column, Disziplin, the discipline it's under, as in Revit's shared
  parameter dialog, in English or German; the import makes each parameter that way. The list's own codes (`[double]`, …) work as
  before. Checked on 2026-12-19 ("P8: the check") and built the same day (Yehia: "You should build it") with a second new column,
  Parametertyp, which he then dropped; rebuilt by 2026-12-22, as under "P8: what's built", and walked and committed that day (bb3ce36).
  The database link follows the same rules (DATABASE_LINK.md, step 17), walked on 2026-12-26.
- **P5. Release** (Yehia's): the import in the three years together, as a new version. **Released on 2027-01-02 as 5.3.2.0, for Revit 2024,
  2026 and 2027.** Everyone updates before converting a model, as an older version would bring the old names back. The link's code went
  along, hidden (DATABASE_LINK.md, "Hidden for now"), and shows in a later release. Revit 2024 and 2026 are walked later (Yehia,
  2027-01-02: "leave the 2024 and 2026 walks for later..we dont use them in the office now"): their code is the same, but nothing made
  since 5.3.1.0 has run there yet, so the usual Planungsdatenbank is loaded once in each before anyone works with it there. Still open:
  - who converts the project models: deleting the old parameters takes their columns out of tables and their rules out of view filters,
    tags need families with the new ones, and a material that isn't in the workbook loses its old values. Until that's settled,
    colleagues choose Keep them for now;
  - the manager's word on the six names (the workbook's rows 69, 82, 87, 89, 90 and 120; "Open").

### P2: what's built (2026-12-02)

- **The reader** (`PlanungsdatenbankParser`) reads the Parameterliste first. Each column of the Objektdatenbank and the
  Materialdatenbank is the listed parameter its own Pset-ID, Parametergruppen-ID and Parametername rows name (`SheetColumns`),
  under its prefixed name, made as the list says (data type, unit, group); its values are kept under that name. A column the list
  hasn't is left out and listed. A material's name, group and fill patterns are read from their columns, as the values' names
  changed (`MaterialFields`). Without a Parameterliste nothing is read, and the load says why once.
- **The add-in's own shared parameter file**, `%LOCALAPPDATA%\MH\RevitTools\MH Parameterliste.txt` (`OwnParameterFile`,
  `PlanungsdatenbankParameterFile`). When it isn't there, the import asks: "Make a new one" or Cancel. Each definition goes in with
  the GUID from its name (`SharedParameterSeeder`, `guidsFromNames`). After a run, Revit has the user's own file again.
- **Add Parameters to Families** no longer asks for a shared parameter file with a Planungsdatenbank; it asks, as before, with the
  Material-Bauteilliste, after the workbook is read, as which file depends on it. The message for elements without a Bauteil_ID
  names the add-in's file to take it from.
- **Automate Material Creation**: with a Planungsdatenbank, Populate puts the material definitions into the add-in's file first,
  each with its GUID, then binds them, and puts Revit's own file back. With the Material-Bauteilliste as before.
- **Compare with Excel** (2027) takes the prefixed names: the workbook's columns are found by them (`WorkbookColumns`), the
  material's own fields come from the reader.
- Checked: on the office's workbook (a copy) the reader gives 36 object and 32 material parameters, every column in the
  Parameterliste, 61 materials with names, groups and patterns, and one problem, Bauteil_ID's column N.
- Reviewed: no defect in the import. Of its notes, the other tools' names are P2b's, and a column whose sheet differs from its
  Kategorie keeps going where its sheet says, as before: the 9 such columns of today's workbook ("Open") would otherwise no longer
  be written. Found on the way: a Kategorie cell may name several categories with ";" between, as "Categories" says, and the
  reader now takes that.

**Walk** (Revit 2027, after the install):
1. Open a test model with a few elements that have a Bauteil_ID from the workbook (BT-1101-01, say), best without the old
   parameters: a new model, or a copy.
2. Add Parameters to Families → pick the Planungsdatenbank. No shared parameter file is asked for. The first time it says the
   add-in's file isn't there: Make a new one.
3. The load lists one problem: the Parameterliste's row 101, Bauteil_ID, until the manager writes `Bauteil_ID` in column N.
4. Choose the Bauteile → Add Parameters…: the elements get the prefixed parameters with the workbook's values, e.g.
   `BAU-GEO-Dicke` under Geometry, and `BAU-SPE-Beschreibung` and `PRI-BES-Beschreibung` as two parameters.
5. Manage → Shared Parameters still shows your own file.
6. Open `%LOCALAPPDATA%\MH\RevitTools\MH Parameterliste.txt` in Notepad: `BAU-GEO-Dicke` has the GUID
   `30e2099e-430f-5c4a-920f-5f4562347aab`.
7. Automate Material Creation → Populate: the materials get `MAT-BES-Materialname`, `MAT-KUN-Kategorie`, `MAT-BOD-Kategorie` and
   the rest, with their values. Create materials and the fill patterns work as before.
8. On the linked model: Database → Compare with Excel lists what it did before, no new differences from the names.
9. Delete the add-in's file and run Add Parameters to Families again: it asks to make a new one, and the elements keep their
   parameters (the same GUIDs: no second `BAU-GEO-Dicke`).

### P3: what's built (2026-12-02)

- **The old names** (`PreviousNames`): the reader works out, column by column, the name 5.3.x gave each one, by 5.3.x's own rule
  (a header the sheet has twice with its Parameterset in brackets, a second clash with its group too). Only columns that have a
  prefixed parameter now count, so nothing is deleted that wouldn't come back. On the office's workbook: 64 old names, such as
  `Beschreibung (Bauteilinformation)` → `BAU-SPE-Beschreibung`, `Kategorie (Material / Boden)` → `MAT-BOD-Kategorie`, and `Typ`
  → `PRI-BES-Typ` and `MAT-SON-Typ`.
- **Found** (`PreviousParameters`): the model's own shared parameters of those names, bound to categories, materials' included;
  and the families' own, seen on a placed element with a Bauteil_ID, as only those families got 5.3.x's parameters (a
  manufacturer's family may have a `Typ` of its own). Bauteil_ID, Revit's own and non-shared parameters are never among them.
- **Asked** (`PreviousParameterRemoval`), when Add Parameters… is clicked with a Planungsdatenbank, before anything is added:
  "This model has N parameters with the old names", listing the model's and each family's (the first 15, all of them under the
  details). Delete them, Keep them for now (the import goes on and adds the new ones beside them), or Cancel (the default; nothing
  happens).
- **Deleted**: if Revit would take other elements along, they're listed first, from a trial that's always undone, and deleted
  only on "Delete them all". The model's own go in one change, and never with anything that wasn't listed: if Revit would take
  more, none of them goes. Then each family's are removed in the family, which is loaded back with the project's own type values
  kept. A report says what went and what didn't.
- **Written back**: after a deletion the import writes every row of the workbook, whatever was chosen, and then the materials'
  values too, as Populate does, since the old ones went from every element and material. It says how many, or, when the model has none
  of the workbook's materials yet, how to make them (since 2027-01-02). A material that isn't in the workbook gets nothing back.
- Not done: schedule columns and view filter rules aren't moved to the new parameters; they lose them, as the question says.
  Families without a placed element that has a Bauteil_ID aren't looked into.

**Walk** (Revit 2027, after the install), on a copy of a model set up with 5.3.x:
1. Add Parameters to Families → the Planungsdatenbank → choose the Bauteile → Add Parameters…
2. The question lists the old parameters: in the model (e.g. `Dicke`, `Beschreibung (Bauteilinformation)`) and in families. Check
   that none of them is someone else's.
3. Delete them. Where Revit would take other elements along, a second question lists them first.
4. The report says how many went from the model and from how many families. The import then writes every row, even with only
   some chosen: an element shows `BAU-GEO-Dicke` with its value and no `Dicke`; Bauteil_ID is still there with its value. A last
   message says how many values the materials got back (`MAT-BES-Materialname` and so on), or that the model has none of them yet.
5. A type value you had changed in the project, in a family that was cleaned, is still yours.
6. Add Parameters… again: the question doesn't come again.
7. On another copy: Keep them for now adds the new ones beside the old; Cancel changes nothing.

### P2c: what's built (2026-12-03)

- **The IFC file** (`IfcPsetFile`): written each time the import reads a Planungsdatenbank (`WorkbookLoader`: Add Parameters to
  Families, Automate Material Creation, and a workbook read again because it changed), as `MH-PSETS.md` (2 and 3) says:
  - two header lines: "MH RevitTools" with its version, when, and the workbook's path and when it was saved;
  - a block per Pset and side: IfcElement, or IfcMaterial for the Kategorie Material, both when the cell names both; the
    elements' blocks first, each in the list's order. Pset names that differ only in case are one Pset, as Revit takes them;
  - a line per parameter: its plain name, its IFC type, its Revit name. Types: `[string]` and `[gpx]` Text, `[integer]` Integer,
    `[double]` Length in m, mm or cm (as the import makes them lengths) and Real without a unit, `[boolean]` Boolean, `[url]`
    URIReference, `[date]` Date;
  - Bauteil_ID goes in as `Bauteil_ID` even while its column N says otherwise (decision 15): the list keeps its row aside for
    this (`ParameterListResult.Identity`), and the load still lists column N. It's the row the list took, if it took one; else
    the row that's only wrong in column N (the first, when there are several alike). Never twice, and none when the list took
    none for another reason;
  - left out, and listed with the load's problems: a name its Pset already has (in any case), a Pset named `Pset_…`, a Pset
    named `ProjectNavigation` (the IFC export's own, which its reader won't take from the file), a `[double]` in another unit
    (none today), a tab or a line break in the name, Revit name or Pset, and a name starting with `#` or `PropertySet:`, which
    the file would read as a note or a Pset. A parameter without a Pset is left out with a note only, as an empty Pset is how
    one is kept out of the IFC (`MH-PSETS.md` 6);
  - UTF-8 with its mark, CR LF; written beside the old one first, then put in its place. A Parameterliste that gives no
    parameters leaves the file as it was, or the export would drop every Pset. One that can't be written, or a path without a
    folder (Windows giving no `%LOCALAPPDATA%`), is a problem; the old file stays and the import goes on;
  - one file per Windows user, whichever Revit year reads the workbook: the export gets the last Parameterliste read, a test
    copy's too.
- **Dates** (`WorkbookDates`, in `SheetGrid`): a cell Excel holds as a date is read as `2027-03-31`, with its time after a space
  if it has one; it came in the PC's language (`31.03.2027 00:00:00`). Text typed in a cell stays as typed, and so does a time
  alone (ClosedXML keeps it as a time) or a 0 in a date cell. A date a model already has in the old form would change once, at
  the next import; none has, as no sheet has a date column.
- **Reviewed** (2026-12-03): its fixes are in. Bauteil_ID's row as above; the `ProjectNavigation`, Revit name and
  `PropertySet:` checks; the path without a folder; more write errors caught (`IfcPsetFile.WriteFor`, which the loader calls);
  the time alone left as it was.
- Checked on a copy of that day's workbook: 13 Psets with 105 properties, `Bauteil_ID` among IDentifier's. 9 rows are left out,
  the clashes the manager's split is for: Produktinformation's Ordner and link of the DAT, CAD, BIM and FOT groups beside ZUL's,
  and `MAT-BOD-Kategorie` beside `MAT-KUN-Kategorie`. The IFC export's own reader (`MhPsetFileReader`, compiled from its source in
  a scratch program) reads the file with no problem. No sheet the import reads has a date column; the Produktdatenbank's one date
  reads `2026-05-27`.

**Walk** (Revit 2027, after the install):
1. Add Parameters to Families → the Planungsdatenbank. The load's problems list 9 more rows than before, such as "… isn't in the
   IFC: the Pset "Produktinformation" for elements has "Ordner" already …", until the manager splits those Psets.
2. Open `%LOCALAPPDATA%\MH\RevitTools\MH IFC Psets.txt` in Notepad: the header names the workbook and when it was saved;
   `PropertySet: IDentifier I IfcElement` has `Bauteil_ID Text Bauteil_ID` among its lines; Bauteilinformation has
   `Dicke Length BAU-GEO-Dicke`; the two IfcMaterial blocks come last.
3. In the IFC export's window, the Property sets tab finds the file: Create property sets is on and lists those 13 Psets. Its own
   walk goes on from there (`MH-PSETS.md` 8).
4. Save the workbook in Excel and run Add Parameters to Families again: the file's second line has the workbook's new time.

**Walked** on 2026-12-04, with P2b's and P2d's (Yehia: "The walkthrough for P2c, P2b and P2d is done, everything works perfectly
fine").

### P2b: what's built (2026-12-04)

- **One list** (`PrefixedNames`, in `Services\Planungsdatenbank` of the three years, under tests): Bauteilnummer, Bauteilgruppe,
  Bauteil and Teilelement as BAU-KAT-…, Ort as BAU-ORT-Ort, and Typ, Beschreibung and Norm as the product's PRI-BES-Typ,
  PRI-BES-Beschreibung and PRI-BES-Produktnorm, made by the list's own rule (`ParameterList.RevitName`). Each is read by that name
  first, then by the plain one; the first that gives a value is taken.
- **Hide Elements** (Show by ID): the Bauteilnummer or the Ort, whichever its first window picks, and the Bauteil it falls back on
  for elements without one. Its windows are as they were and still offer Bauteilnummer and Ort.
- **Tabelle erstellen, Einbauteile**: the elements it takes (those with a Bauteilnummer), their sections (Bauteilgruppe), their
  order and the columns, by the list. Material is read by its name, as before.
- **Its rows from Excel** ("Aus Excel hinzufügen…", `ExcelTableRows`, under tests): a Planungsdatenbank's row goes by its
  Bauteilnummer, as the model's rows do. Before, it went by its Bauteil_ID: its Baut.-Nr. showed `ET-3333-01`, it came in beside
  the modelled one of the same number, and leaving its number out didn't leave it out. Its values are read by the list too, so it
  gets its section (it went under "(Ohne Gruppe)" since P2) and its cells. Two rows of one Bauteilnummer give one row, the first
  picked, as with the model's. A Material-Bauteilliste's rows are as before. The picker still lists the rows by their keys, the
  Bauteil_IDs, under "Bauteilnummern aus Excel" (its window is left as it is).
- Checked on a copy of that day's workbook, every row picked: 1101 Bodenplatte under Konstruktion, 3333 "Schlitzrinne, links"
  under Entwässerung, 6565 and 3454 under Baugrund. Typ, Beschreibung and Norm are empty for the Einbauteile, as their cells hold
  `[ET]` until the product's values come; BT-1101-01's Beschreibung is the workbook's `bes`.
- What isn't changed, and why: under "Names written into the code".
- **Reviewed** (2026-12-04): nothing critical or high. Its fixes are in: Hide Elements takes a text of spaces only as no value, as
  the table does, so an empty new parameter doesn't hide the old one's value; without a name nothing is looked up. Kept as
  they are: two rows of one Bauteilnummer give one row, as the model's do (the table has a row per number); a row without a
  Bauteilnummer goes by its key, as before; a model's section name isn't trimmed, as before.

**Walk:** with P2d's, which changed what this one looked at (under "P2d: what's built"). Walked on 2026-12-04.

### P2d: the plan (2026-12-04)

Two tools on the ribbon pick elements by their Bauteilnummer. They switch to the Bauteil_ID, read as the import reads it
(`ElementKey`: `Bauteil_ID`, or `Bauteil-ID` where typed so by hand):
- **Hide Elements** (Show by ID): its first window offers Bauteil_ID and Ort; Bauteilnummer goes. The list has the elements'
  Bauteil_IDs; an element without one is listed by its Bauteil name, as an element without a value is today. Its windows' words
  and its tooltip say Bauteil_ID, or Ort, where they say Bauteilnummer; the windows are as they were otherwise.
- **Tabelle erstellen, Einbauteile:** a row per Bauteil_ID, not per Bauteilnummer. Today two Teilelemente of one number (say
  BT-1101-01 and BT-1101-02) give one row, the first found, and the other is missing. It takes the elements with a
  Bauteil_ID. Rows from Excel go by their key, which is their Bauteil_ID already, so P2b's step to their Bauteilnummer goes. The
  two pickers ("Aus Excel hinzufügen…", "Bauteilnummern wählen…") list Bauteil_IDs and say so.

Already by the Bauteil_ID, so nothing to do: Add Parameters to Families and Automate Material Creation with a Planungsdatenbank,
and the database link. Add Parameters to Families' tooltip still says "nach Bauteilnummer"; it gets "nach Bauteil-ID, bei einer
Material-Bauteilliste nach Bauteilnummer". Not changed: the Material-Bauteilliste's own matching, as it has no Bauteil_ID column
(decision 13), and the code nothing runs (under "Names written into the code").

**Two questions for Yehia:**
1. What the table's number column shows:
   - a. the Bauteil_ID (BT-1101-01), titled "Bauteil-ID", the rows in its order; the column gets wider where needed, from
     Beschreibung's width. Recommended: it's what tells the rows apart, and it holds the number.
   - b. the Bauteilnummer (1101), titled "Baut.-Nr." as now, the rows in its order; two Teilelemente of one number show the same
     number, each with its own Teilelement.
2. A model set up from the Material-Bauteilliste has no Bauteil_ID:
   - a. where an element has no Bauteil_ID, both tools take its Bauteilnummer, as before. Recommended: those models keep
     working, as the Material-Bauteilliste stays (decision 13).
   - b. Bauteil_ID only: such a model's table comes out empty, and Hide Elements lists its Bauteil names.

**Answers** (Yehia, 2026-12-04): 1a ("do 1a"). The second wasn't answered: built as 2a, the recommended one, which keeps today's
behaviour for those models; Bauteil_ID only would be one line in `PrefixedNames.KeyOf`. Then 2b for Hide Elements (Yehia: "Hide
elements will use bautielnummer if we chose the Material-Bauteilliste or not? If not then always use Bauteil_ID"): it took the
Bauteilnummer of any element without a Bauteil_ID, whatever workbook was read, so it reads the Bauteil_ID alone now. The table
keeps 2a (Yehia, asked the same day: "Keep fallback"): an old model from the Material-Bauteilliste keeps its table, and in a model
filled from a Planungsdatenbank an element with a Bauteilnummer has a Bauteil_ID anyway, as the import finds elements by it.

### P2d: what's built (2026-12-04)

Built after P2b and before its install, so one install and one walk cover P2c, P2b and P2d.
- **The table's key** (`PrefixedNames.KeyOf`, under tests): an element's Bauteil_ID, read as `Bauteil_ID`, then `Bauteil-ID`;
  else its Bauteilnummer (BAU-KAT-Bauteilnummer, then the plain one); trimmed. The import's `ElementKey` takes the two spellings
  from the same list now, so the import, Hide Elements and the table read the Bauteil_ID alike.
- **Hide Elements** (Show by ID): its first window offers Bauteil_ID and Ort. By Bauteil_ID each element is listed and matched by
  its Bauteil_ID alone, never its Bauteilnummer, whatever workbook was read (2b, under "Answers"); by Ort by its Ort; an element
  without one by its Bauteil name, as before. The list window's words name the one picked
  ("Select one or more Bauteil_ID values to hide:"), and its values are in natural order (BT-201-01 before BT-1101-01). Its
  tooltip: "nach Bauteil-ID oder Ort". Its windows are otherwise as they were.
- **Tabelle erstellen, Einbauteile:** a row per key in a Bauteilgruppe, the key in the first column, now titled "Bauteil-ID",
  25 mm wide (Beschreibung 120.6 mm, the table as wide as before); rows in natural order. It takes the elements with a key.
  `ITableTemplate` has the key as `KeyOf`.
- **Its rows from Excel** (`ExcelTableRows`, under tests): each goes by its key, a Planungsdatenbank's Bauteil_ID, a
  Material-Bauteilliste's Bauteilnummer; the model's row of that key wins, and a key left out stays out. Two Teilelemente of one
  Bauteilnummer are two rows (P2b's one row per number is gone).
- **The table's window and pickers** say Bauteil-IDs where they said Bauteilnummern ("Bauteil-IDs wählen…", "Bauteil-IDs aus
  Excel"), and Bauteilnummern while a Material-Bauteilliste is loaded; the pickers list in the table's order.
- Add Parameters to Families' tooltip: "nach Bauteil-ID, bei einer Material-Bauteilliste nach Bauteilnummer".
- Checked on the copy of that day's workbook, every row picked: BT-1101-01 under Konstruktion with Bauteil-ID `BT-1101-01`,
  Bodenplatte and Beschreibung `bes`.
- 1221 tests pass without the database; 2024 (Visual Studio's MSBuild), 2026 and 2027 compile; nothing installed yet.
- **Reviewed** (2026-12-04): nothing critical or high. Its fix is in: Hide Elements matches a Bauteil_ID whatever its case, as the
  import does (`bt-1101-01` is BT-1101-01). Kept as they are: a workbook that doesn't fit its model gives both kinds of key (a
  Planungsdatenbank loaded while an element has only its Bauteilnummer: that element's row goes by its number, the Excel rows by
  their Bauteil_IDs), and the window's words follow the loaded workbook; the "nothing found" message names the Bauteil_ID only,
  what a new model has; an element's key is read twice, to take it and for its row; the list window's default name is unused.

**Walk** (Revit 2027, after the install; the model of P2's walk). It covers P2b too; P2c's steps 2 to 4 are under "P2c: what's
built". BT-1101-01 is the row to go by:
1. Hover Hide Elements: its tooltip says "nach Bauteil-ID oder Ort". Click it: the first window offers Bauteil_ID and Ort, with
   Bauteil_ID picked → OK: the list asks for "Bauteil_ID values" and has the elements' Bauteil_IDs, BT-1101-01 among them. Tick
   BT-1101-01 → Isolate: only its elements stay. Hide Elements → Unhide All.
2. Hide Elements → Ort → OK: the words say Ort. No element has an Ort from that workbook (`[Modeller]`), so the list has the
   Bauteil names, Bodenplatte among them, from BAU-KAT-Bauteil. Tick Bodenplatte → Isolate: the same elements as in 1. Unhide All.
3. Copy BT-1101-01's element in the active view and give the copy the Bauteil_ID `BT-1101-02`. Tabelle erstellen → Einbauteile,
   Excel → Erstellen: under Konstruktion two rows, `BT-1101-01` and `BT-1101-02`, both Bodenplatte with Beschreibung `bes` (before
   P2d one of them was missing). The first column is titled Bauteil-ID; Typ is Revit's type name, as no PRI-BES-Typ has a value.
4. Tabelle erstellen → "Bauteil-IDs wählen…" → leave out BT-1101-02 → Erstellen: only BT-1101-01 is in the table.
5. Tabelle erstellen → "Aus Excel hinzufügen…": the window is titled "Bauteil-IDs aus Excel" → tick BT-1101-01 → Erstellen:
   it's in the table once. Delete the copy of step 3.
6. If a model from the Material-Bauteilliste is at hand (not needed): Hide Elements → Bauteil_ID lists its Bauteil names, as it
   has no Bauteil_ID; the table has a row per Bauteilnummer under the Bauteil-ID title.

**Walked** on 2026-12-04, with P2c's (Yehia: "everything works perfectly fine").

### P4: what's built (2026-12-05)

Built on Yehia's word ("Proceed with P4."), in the 2027 link and its library. Converting stays with the Excel import (Yehia,
2026-12-05: "Then add the hint and leave the import to excel"): Check parameters points to it.
- **A parameter's place by its categories** (`LinkParameter`, under tests): on materials where `revit.ParameterCategories` names
  OST_Materials, on elements where it names any other category, on both where it names both. One without a category the add-in
  knows counts as on elements, as before, and Check parameters says why it can't be added. `revit.Parameters`' Target is no
  longer read. The change list, Apply, Compare with Excel and the pane's elements go by it; the values of a parameter on both
  are listed on elements and on materials.
- **The last pull kept on the PC** has a new layout (version 4, without Target): an older one is ignored, so the pane reads the
  database again once after the install.
- **Bauteil_ID by its name in Check parameters** (`ParameterCheck`, under tests; decision 15). Where the model has a parameter
  called exactly `Bauteil_ID` or `Bauteil-ID` on the category (the names the pane and the import read), shared or not and
  whatever its GUID, its row is Ready: "Found by its name; Bauteil_ID is never replaced." Replace never counts it. Where the
  model has its own only on other categories, nothing is added beside it: "The model's own Bauteil_ID isn't on this category:
  add the category to it in Manage → Project Parameters." With the database's GUID, or with none in the model, it's checked like
  any other. The dialog's subtitle says so: "The link finds each parameter by its GUID from the master shared parameter file,
  MH_Parameter.txt (date), and Bauteil_ID by its name."
- **A hint where the model still has 5.3.x's names** (`ParameterCheck.OldNames`, `ParameterCheckTexts.OldNamesHint`, under
  tests; added 2026-12-05). A model's shared parameter counts as an old name when neither its GUID nor its name is one of the
  database's, and its name, or its name without the brackets at the end ("Beschreibung (Bauteilinformation)"), is a database
  parameter's plain name; Bauteil_ID never counts. Then the banner over the list says, for example: "This model still has 5.3.x's
  names. “Beschreibung (Bauteilinformation)” and “Dicke” are old names of database parameters. Convert the model first with Add
  Parameters to Families and the Planungsdatenbank: it removes them and fills the new ones. Add here would put the new ones beside
  them." It names three at most, then "and N more". A problem with the master file is said first, and after Add or Replace the
  banner says what was done.
- **The library's names:** nothing to switch. The change list and Compare with Excel go by the dictionary's name and set, not by
  the Revit name, so the prefixes don't touch them; a stale example in a comment is updated.
- **The tests' views** (`RevitViews.sql`, the stand-in tables): `revit.Parameters` and `revit.ParameterCategories` as Studio's
  `RevitViewsNeedTheRevitName` has them, Target included, as Studio's still has it. The stand-in parameters have prefixed names,
  one with spaces around it, and one has none, so it's left out with its values.
- Dev's tests (LocalDB, so Yehia runs them in a normal window) also check that each Revit name is the set, group and name, but
  Bauteil_ID's.
- 1233 tests pass without the database; 2024 (Visual Studio's MSBuild), 2026 and 2027 compile. With the hint, 1235. Installed on
  2026-12-05 with DATABASE_LINK.md's steps 15 and 16 (Yehia: "Yes revit is closed"); walked and committed on 2026-12-08 (6897f9b).
- **Reviewed** (2026-12-05): nothing critical or high. Its fixes are in: a model's parameter counts as its Bauteil_ID only under
  exactly the names the pane and the import read (`bauteil_id` doesn't), and the database's Bauteil_ID is known by its name
  even with spaces around it, as missing it would offer the model's for Replace. Kept as they are: a parameter without a known
  category counts as on elements, as before; where a model has both spellings on different categories, the note names one of
  them; the values of a parameter on both are compared on both sides in Compare with Excel, as they are in the database.

**Walk** (Revit 2027, after the install, on dev; the model of P2's walk, linked to 1761-01 Ulm). BT-1101-01 is the row to go by:
1. Open the Database pane: it reads the database (once anew, as the kept pull is of the older layout). BT-1101-01 and the
   materials list their changes as before.
2. Database → Check parameters: the subtitle ends "…, and Bauteil_ID by its name." The names are the prefixed ones. Bauteil_ID
   is Ready; where the model's has another GUID than the database's, its note says "Found by its name; Bauteil_ID is never
   replaced.", and the Replace button doesn't count it.
3. The six names under "Open" (`REV-DAR-…`, `BAU-SPE-Betonstahl Mat.-ID`, `ADR-KAT-Adresse-ID`, `STA-KAT-Status_ID`) are Missing,
   as expected until the sheet changes: leave them, don't Add.
4. Compare with Excel, with the workbook of P2's walk: it opens and compares as before.
5. If you have a model that wasn't converted yet (one 5.3.x imported into, linked): Check parameters shows the hint over the list,
   naming a few of its old names, such as “Dicke”. Don't Add there; the import converts it.

### P4c: what's built (2026-12-05)

Built on Yehia's word ("Yes, build it"), in the 2027 link and its library. He asked for it: "the database link doesnt need to know
if typ is either PRI-BES-Typ or MAT-SON-Typ, it jsut needs to know that Typ is an old parameter, becuase it doesnt have the prefix
and happens to be in our parameters list, then offers it for deletion". It deletes and doesn't convert, so the decision above
stands: the new parameters come from Add, their values from Apply.
- **What counts as old:** the hint's names (`ParameterCheck.OldNames`, as under P4). Each goes the way Replace's old parameter goes,
  with nothing bound in its place (`ParameterCheck.ToDeleteOld`, `ParameterToReplace.DeleteOnly`, under tests).
- **The button** "Delete 15 old parameters…" sits beside the hint, only while there is one. The hint now reads: "This model still
  has 5.3.x's names. “Bauteil”, “Bauteilgruppe”, “Bauteilnummer” and 12 more are old names of database parameters. Delete them
  first: here, then Add the new ones and apply their values in the Database pane; or with Add Parameters to Families and the
  Planungsdatenbank, which also removes them from families and fills the new ones. Add alone would put the new ones beside them."
  (Since the families, below, it says where they are, and the import "also makes and fills the new ones".)
- **The first question** (Revit's dialog, Keep as the default): "Delete 15 old parameters?", naming them (15 at most; all of them
  under the details when there are more). It says their values go in every element and on every category; to check that none is
  someone else's; that Add puts the new ones in and Apply fills them for the elements the database has; that old parameters inside
  families stay; and that Undo puts everything back. Delete them / Keep them. (Since the families, below, it lists them too and
  says how they go and come back.)
- **Then Replace's steps, in their delete words:** where schedules or view filters use some, "Delete 2 parameters that 2 schedules
  and a view filter use?", with Delete all 15 / Delete only the other 13 / Keep them. Where Revit would delete other elements with
  some, the list "Delete old parameters": "Deleting 3 parameters also deletes 6 elements", with Delete 6 elements and the 15
  parameters / Delete only the other 12 / Go through them in Revit / Cancel. Go through them in Revit opens step 16's window,
  "Elements that would go with the old parameters", and its 3D view "MH Delete old parameters - elements it would delete"; nothing
  is deleted then.
- **In Revit** (`ParameterAdder.DeleteOld`): one transaction, "Delete old MH parameters", so one Undo, with a sub-transaction for each
  parameter. One that changed since the check, or that would take an element that wasn't listed, stays; the others still go.
- **Afterwards** the check runs again: the prefixed parameters are Missing, the hint is gone (or names what's left), and the banner
  says "Deleted 15 old parameters. Add puts the new ones in, where they're missing; then apply their values in the Database pane.",
  or "Deleted 13 old parameters, not all." with the reasons (three at most, then "And N more.").
- Step 16's window says "Nothing was deleted." and, for a row whose element went, "… isn't in the model any more: it was deleted
  since the list opened.", for Replace and for this alike.
- 1276 tests pass without the database; 2024 (Visual Studio's MSBuild), 2026 and 2027 compile. Drawn off screen: the dialog with 15
  old names, after deleting all of them and all but two, with the master file unreadable and after a failed read of the model; both
  lists in their delete words. Installed on 2026-12-06, with the families, their guard and P6. Walked and committed on
  2026-12-08 (6897f9b).
- **Reviewed** (2026-12-05): nothing critical or high. Its fixes are in: the button is greyed out while the master file can't be
  read, as Add couldn't put the new ones in afterwards, and its tip says so; Revit's answer to each parameter's commit is checked,
  for Replace's swaps too; and where the model can't be read again after Add, Replace or a deletion, the banner says the list
  couldn't follow, never that the change failed. Kept as it is: a colleague's shared parameter with a database parameter's plain
  name, such as "Typ", counts as old too, by Yehia's rule; the first question names each one to check, and Undo brings them back.

**Walk** (Revit 2027, after the install, on a copy of a model 5.3.x imported into, such as the one of the screenshot, linked;
deleting takes values):
1. Database → Check parameters: the hint over the list ends "…Add alone would put the new ones beside them.", with **Delete 15 old
   parameters…** beside it.
2. Click it: "Delete 15 old parameters?" names them. **Keep them** changes nothing.
3. Click it again, **Delete them.** Where schedules or view filters use some, the next question names them, in delete words; where
   Revit would delete other elements with some, the list "Delete old parameters" opens. If neither comes, the model has none of
   either, and step 16 can't be walked on it.
4. In the list, **Go through them in Revit:** step 16's walk (`DATABASE_LINK.md`, step 16), in "Elements that would go with the old
   parameters". Nothing is deleted. Then open Check parameters again.
5. Delete: the banner says what was deleted, the hint is gone, and the prefixed parameters are Missing. Undo (Ctrl+Z) brings all of
   them back with their values, as the one step "Delete old MH parameters"; then redo it.
6. **Add**, then Apply in the Database pane: BT-1101-01's new parameters get their values.
7. The families: walked under "P4c: families too", as they go too since then.

### P4c: families too (built 2026-12-05)

Yehia, 2026-12-05: "Please make it so it deletes also family parameters, values can always be replaced because we have the data
either in the excel or database." Planned the same day; built on his word ("Build both now"), in the 2027 link and its library.
- **Found** as the Excel import finds them (P3, `PreviousParameters`; here `FamilyParameterScan`): a loadable family's own shared
  parameters, seen on a placed instance that has a Bauteil_ID, as only those families got 5.3.x's parameters. A manufacturer's
  family that never got a Bauteil_ID keeps its own "Typ", whose values are in neither the Excel nor the database. In-place and
  system families have no family to clean. The same rule for an old name as the model's (`ParameterCheck.OldInFamilies`, under
  tests). A family's parameter with the GUID of one the model has as a project parameter is the model's: it's left out at first,
  and found again once the model's has gone.
- **Shown:** the hint says where they are, "…are old names of database parameters, in the model and in 6 families." ("in a
  family"; "in 6 families" when the model's are gone), and ends "…or with Add Parameters to Families and the Planungsdatenbank,
  which also makes and fills the new ones. Add alone would put the new ones beside them." The button counts all of them, "Delete
  33 old parameters…".
- **The first question** lists the model's under "In the model:", then each family on a line under "In 6 families:", e.g.
  "• Konsole: “Breite”, “Dicke”, “Hersteller” and 2 more" (10 families at most; then all of them under the details). It says:
  "Each family is opened, cleaned and loaded back, keeping the project's type values; one that has one of the model's old
  parameters too loses it as well. Undo puts the model's back in one step, and each family's in one of its own. Schedules and
  view filters are asked about for the model's, not the families': check those afterwards." One family's one parameter: "Delete
  “Typ” from the family “Schalungsanker”?"
- **Deleted** in two parts. The model's first, through Replace's questions and step 16's list as before: Keep them, Cancel or
  Go through them in Revit stops it all, families included. Then the model and its families are read again, and each family
  with old parameters is opened, cleaned (one step, "Remove old MH parameters"), loaded back keeping the project's type values,
  and closed without saving a file (`FamilyParameterCleaner`). A family that fails is named and keeps them, e.g. "Ankerschiene
  HTA: it couldn't be loaded back, so it keeps its old parameters.", and the others still go.
- **Undo:** the model's part is one step, "Delete old MH parameters"; each family's loading back is one of its own, as with the
  import (P3).
- **The banner:** "Deleted 15 old parameters from the model and 19 from 6 families." ("…from a family", "…from 3 families" when
  the model had none), then what didn't go, as before.
- **Time:** each family is opened and loaded back, a few seconds each; the cursor waits.
- 1302 tests pass without the database (with P6's); 2024 (Visual Studio's MSBuild), 2026 and 2027 compile. Drawn off screen: the
  dialog with the model's and six families' old names, after deleting all of them, after one family failed and the model kept
  two, with only families left, and with one family. Installed on 2026-12-06, with the guard (below). Walked and committed on
  2026-12-08 (6897f9b).
- **Reviewed** (2026-12-05, with P6): nothing critical. Its fixes are in: a family that fails in any other way is named too, and
  the others still go; one that won't close after loading back still counts; the question says that schedules and view filters
  are asked about for the model's only (above). Kept as it is, and put to Yehia: a family's parameter is old by its name, as the
  model's are by his rule, so a manufacturer's family that got a Bauteil_ID loses a "Länge" of its own too, values the Excel and
  the database don't have. The question names each family's, Keep is the default, and Undo brings it back. The import's
  converting (P3) does the same with the workbook's names. Also kept: the families are read again at each check of the dialog,
  which only a very large model would notice.
- **The guard** (2026-12-06; Yehia: "I want you to add a guard but don't skip those parameters, the guard should instead simply
  rename the family parameter and retain the value", then "Pleas just make it rename it to the parameter name with prefix"): an
  old parameter the family uses itself isn't removed, as its formulas and dimensions would go with it. Uses
  (`FamilyParameterUses`): it has a formula, it's named in another one's formula (as a whole name, any case: `FormulaText`, under
  tests), it labels a dimension or an array or reports one, or a nested family's, a material's or a visibility parameter is
  linked to it. It becomes the database's parameter of its name, prefix and all: "Länge" and "Länge (Abmessungen)" become
  "PRI-ABM-Länge", shared, with the database's GUID from the master file's copy, as Add would put it in (`OldParameterTarget`,
  under tests; its whole name first, as a database name may have brackets of its own). Where the database has several of that
  name, the family's category decides; one on materials only is left out, and so is Bauteil_ID. Revit's ReplaceParameter swaps it in place, instance or type as it was, and carries its formulas,
  dimensions and links over. Its values in the model are read by the old GUID before the family is loaded back, each instance's
  for an instance parameter and each type's for a type parameter (`KeptParameterValues`), and put back by the database's GUID
  after it, in the family's one Undo step ("Remove old MH parameters: Konsole"); also over a value Apply had given the model's
  own already, so the pane then shows where it differs from the database. One the family works out itself, by a formula or a
  dimension, is left to it. If a value can't be put back, as on an element someone else has in a workshared model, the whole
  family is undone and named, e.g. "Konsole: Revit refused the value of “Länge” on the element with id 123456 (…), so it keeps
  its old parameters." Check parameters and the IFC export take it for the database's parameter, not an old one.
- **When it stays** as it is, named, while the family's other old ones still go: "Konsole: “Länge” stays: the family uses it,
  and …" with "…the family has “PRI-ABM-Länge” already." (Revit takes no second parameter of one name or GUID in a family, such
  as when the import put the new one in), "…“PRI-ABM-Länge” holds another kind of value (Number, not Length)." (a formula or a
  dimension needs the same kind), "…the model has “PRI-ABM-Länge” as an instance parameter, the family as a type one." (Revit
  takes the model's for the family's elements, so the kept values would have nowhere to go), "…the database has several of that
  name, none of them on the family's category: …", "…“PRI-ABM-Länge” isn't in the master shared parameter file yet.", "…Revit
  couldn't open the copy of the master shared parameter file." or "…Revit refused to rename it (…)." Closed worksets are only
  named when nothing else stands in the way. Revit's shared parameter file is the copy from the first family that needs it, read
  afresh for each, then the user's own again (`MasterFileDefinitions`, Add's own way).
- **Closed worksets:** their elements can't be read, so while any is closed an instance parameter the family uses stays as it
  is: "Konsole: “Länge” stays: the family uses it, and the values of elements in closed worksets couldn't be kept. Open all
  worksets, then delete again." Type parameters and the family's other old ones still go.
- **Groups:** a value put back on an element in a group with copies elsewhere may be refused by Revit; then the family is undone
  and named with Revit's reason, as above.
- **Its texts:** the question adds "Where a family uses one itself, in a formula, a dimension or a nested element, it's renamed
  instead, to the database's name with its prefix, and keeps its values." ("Where the family uses it itself" for one family and
  one parameter), and with families only it ends "Undo puts the family back." or "Undo puts each family back in a step of its
  own." The banner: "Deleted 3 old parameters from 2 families. Renamed 1 that its family uses, keeping its values: “Länge” to
  “PRI-ABM-Länge” in Anker. Add puts the new ones in, …" (three named, then "and N more").
- **Not seen:** a family nested as shared in another is cleaned on its own, so a host family's link to its old parameter goes.
- **First built** (2026-12-06) as the family's own "Länge Familie", no longer shared; changed the same day on Yehia's word above.
  That one was reviewed (nothing critical; its fixes are in: closed worksets and reporting parameters, a name in a formula found
  as a whole name, plainer problem texts) and installed in 2027 with P4, the hint, steps 15 and 16, P4c and P6.
- With the database's name: 1335 tests pass without the database; 2027 compiles (2024 and 2026 have neither the link nor its
  library). Left to the walk: whether Revit's swap carries another parameter's formula over to the new name, dashes and all, as
  its docs say. If it doesn't, Revit refuses and the parameter stays, named, with nothing lost. Installed by Yehia, walked and
  committed on 2026-12-08 (6897f9b).
- **Reviewed** (2026-12-06): nothing critical. Its fixes are in: the model's binding of the other kind (above), the whole name
  before the plain part, the master file read afresh for each family, and closed worksets named last. Kept as they are: a value
  Revit works out itself, by a formula, isn't put back, as it comes out the same; a family with only renamed parameters isn't
  in "from N families", which counts deletions, and the banner names it with its renamed one; loading a family back has no
  handler of its own for Revit's messages, as with the import (P3), so a message Revit shows then is for the walk to note.

**Walk** (Revit 2027, after the install, on a copy of a model 5.3.x imported into, linked; deleting takes values):
1. Database → Check parameters: the hint ends its first sentence "…in the model and in N families.", and the button counts both.
2. Click it: the question lists the model's, then each family with its old names. **Keep them** changes nothing.
3. **Delete them**, through the questions as in P4c's walk. The cursor waits while the families are opened and loaded back.
4. The banner says how many went from the model and from how many families; the hint is gone. Edit one of the families: its old
   parameters are gone, and its types kept their values in the model.
5. Undo (Ctrl+Z) takes back one family at a time, then the model's in one step.
6. Add, then Apply in the Database pane, as in P4c's walk.
7. The guard. Beforehand, in one family with an old parameter of a length, such as "Länge": use it in another parameter's
   formula (the case to see), and if you like label a dimension with it too; load the family back, keeping the values. Then
   Delete old parameters: the banner says "Renamed 1 that its family uses, keeping its values: “Länge” to “PRI-ABM-Länge” in …".
   Edit the family: "PRI-ABM-Länge" is a shared parameter, and the formula (and the dimension) uses it. In the model, each
   instance or type shows under "PRI-ABM-Länge" the value it had under "Länge", Check parameters doesn't count it as old, and the
   pane shows where it differs from the database. One Ctrl+Z puts the family back as it was.

### P6: what's built (2026-12-05)

Built on Yehia's word ("Build both now"), in the 2027 link and its library, with Studio's `AddParameterPset` in dev.
- **The file:** `%LOCALAPPDATA%\MH\RevitTools\MH IFC Psets (database).txt`, beside the import's `MH IFC Psets.txt`, written by the
  import's own writer (`IfcPsetFile`, shared source), so both follow P2c's rules: a block per Pset and side, a line per
  parameter. Its second line says where from: "# from the MH database CADSQL · MH_Database (read 2026-12-05 14:02)".
- **From the database's parameters** (`DatabaseIfcPsets`, under tests): each as the sheet's row would be, in Parameter-ID
  (`Code`) order, so of two that clash the same one stays as in the Excel's file. Its categories give the side (OST_Materials:
  IfcMaterial; any other: IfcElement; both: both), and Coordinates is the sheet's [gpx], text. Left out and said, as the Excel's
  are, with the Parameter-ID ("MH database, Nr 00040: …"): a parameter whose Revit name isn't its set, group and name, and one
  with a Pset but no category the views know.
- **When:** the Database pane writes it each time it reads the database anew (not from the pull kept on the PC), on its own
  thread once the pane has the news (since 2026-12-22 inside Revit, once it's idle, as only Revit knows its data types:
  DATABASE_LINK.md, step 17), and only when the property sets would change: the first lines' dates don't count. A
  database that gives no parameters, none with a Pset, or none that can go into the IFC leaves the file as it is, as the export
  would drop every property set it had from it. A file that can't be written, as when the export has it open, is tried again at
  the next check. What it did and what it left out go to the add-in's trace, as the pane's other background notes do.
- **The pull kept on the PC** has a new layout (version 5, with each parameter's Code and Pset): an older one is ignored, so the
  pane reads the database again once after the install.
- **Release:** the link now reads `Code` and `Pset` from `revit.Parameters`, so Studio's `20261205104219_AddParameterPset` has to
  be on CADSQL before the link's release.
- **The IFC export** reads the file its Property sets tab has ticked: the IFC session's part (the prompt of 2026-12-05). Until it
  has the tick boxes, it reads the Excel's only.
- Dev's tests (LocalDB, so Yehia runs them in a normal window) check that the views give Code and Pset trimmed, and that dev's
  parameters have a five-digit Parameter-ID and most of them a Pset.
- 1302 tests pass without the database; 2024 (Visual Studio's MSBuild), 2026 and 2027 compile. Installed on 2026-12-06, with the
  families' guard. Walked and committed on 2026-12-08 (6897f9b).
- **Reviewed** (2026-12-05, with the families): its fixes are in, the three last points under "When" above.
- **Which property sets changed** (2026-12-06; Yehia: "a section that gives feedback of the Pset, if the Pset has changed for
  some parameters, it states them"): when the pane writes the file anew, it compares it with the one before (`IfcPsetChanges`,
  under tests) and lists, in a section of its own at the bottom of the Changes tab, each parameter by its Revit name whose
  property set changed: "Bauteilinformation → Geometrie", "now in Geometrie" (it wasn't in the file), or "no longer in a
  property set (was in Bauteilinformation)". Its title is "IFC property sets changed · N parameters", with "Written to “MH IFC
  Psets (database).txt” today 14:32." under it; it opens by itself, its title closes it, and it stays until Done takes it off
  (below), or Revit closes. Only the property sets count: a type, the order or the first lines don't, and a parameter on
  elements and materials counts once. Nothing on the first file (there was none before), nor when it couldn't be written. The
  trace has the same lines. Reviewed: nothing important (kept as meant: a later file that changes no set leaves the list as it
  was; a renamed parameter shows twice, "now in" and "no longer in"). 1347 tests pass; 2027 compiles. Yehia built and installed
  it ("I'll build and install"); walked and committed on 2026-12-08 (6897f9b).
- **Done** (2026-12-08; Yehia: "include a check mark, that when pressed confirms that the user has acknlowdged the changes,
  created the Psets in the IFC navigator window..upon pressing the check mark this should remove all the summary of changes"):
  the section's button with a check mark, "Done", takes the list off once its property sets are created in the IFC navigator;
  it stays below the list when the list is closed, as Create… does for the materials. Until then a newer file's changes join
  the list rather than replace it (`IfcPsetChanges.With`, under tests): a parameter changed again goes from where it was before
  the list began to where it is now, and drops out when that's where it was; a new one comes last. Done takes off only the list
  the pane shows, never one a newer file has just added to. The list is still kept in Revit's memory only: closing Revit drops
  it, done or not, and the next Revit doesn't show it again, as the file has those changes already. Reviewed: nothing
  important. 1350 tests pass; 2027 compiles. Installed and committed on 2026-12-08; walked on 2026-12-19.

**Walk** (Revit 2027, after the install, on dev):
1. Open the Database pane on a linked model, so it reads the database: `%LOCALAPPDATA%\MH\RevitTools\MH IFC Psets
   (database).txt` is there, its second line "# from the MH database … (read …)".
2. Put it beside `MH IFC Psets.txt` from an import of a workbook of the same day: below the first two lines they're the same,
   but for the six names under "Open".
3. Close and open the pane again: the file's "Date modified" stays, as nothing changed.
4. Once the IFC session has its tick boxes: tick the database's, export, and the MH property sets are there as with the Excel's.
5. Which property sets changed: in Studio (dev), give one parameter another Pset, and one without a Pset a Pset; then Check now
   in the pane. At the bottom of the Changes tab, "IFC PROPERTY SETS CHANGED · 2 PARAMETERS" lists them ("A → B" and "now in
   B") with "Written to … today HH:MM". Its title closes and opens it. Check now again: the section stays as it is, and so does
   the file's "Date modified".
6. Done: with that list on show, give a third parameter another Pset in Studio and Check now: it joins the list as the third,
   and the first two stay. Take the Pset back off the second one and Check now: the second drops out, as if it had never
   changed ("· 2 PARAMETERS"). Click ✓ Done: the section goes. Check now: it stays gone. Change one more Pset and Check now: the
   section comes back with that one only.

### P7: what's built (2026-12-08)

Yehia, 2026-12-08: "Yes make it add all the parameters, just that it doesn't overwrite values if it is empty in excel or has the
[Modeller] indication".

- Add Parameters gives each matched element every parameter of the Objektdatenbank, whether its row has a value for it or not:
  into the family of a matched family instance, onto the category of another matched element, the same ways as before
  (`ParametersToAdd`, without Revit, under tests; shared source in the three years). Before, an element got only the
  parameters its row had a value for, so a column empty in every row made no parameter at all (in the workbook of 2026-12-03,
  14 of the 36, such as `BAU-GEO-Dicke`).
- The values are written as before: a cell that's empty or holds [Modeller] isn't read as a value, so it never overwrites what
  a modeller typed in Revit, and a parameter added for it stays empty until someone fills it. [ET], - and TBT are left out the
  same way, as they always were, and as the link leaves them. A real value in the workbook still overwrites another one in
  Revit, as it always has.
- Only the Planungsdatenbank: the Material-Bauteilliste stays as it is (its rows have every column, blank or not, anyway).
  Materials had every parameter of the Materialdatenbank already: those are bound to the Materials category.
- The first Add Parameters after the install opens, fills and loads back each matched family that lacks any of them, once.
- A parameter a family refuses is listed under "Not added" with the family's name, and the others still go in; the family is
  closed whatever happens, and loaded back only when it got something. Before, one refusal ended the run and left the family
  open, which mattered little while only the parameters with values went in (the review's point).

**Walk** (Revit 2027, after the install; a model whose elements have their Bauteil_IDs, which the link's Add hasn't set up, as
that puts the database's parameters on whole categories):
1. Pick a column BT-1101-01's row has no value for, empty or [Modeller]: its element hasn't that parameter under Properties.
2. Add Parameters for BT-1101-01: the element has every parameter of the Objektdatenbank now, that one empty; the others have
   the workbook's values, as before.
3. Type a value into that parameter, and into one the workbook has as [Modeller]; then Add Parameters again: both stay.
4. A matched element that's no family instance (a wall or a floor): the same, with the parameters on its category.

### P8: the check (2026-12-19)

*As it was then. Yehia redesigned P8 the same day: no Parametertyp, Revit's name in Datentyp instead, and both languages. What
counts now is under "P8: what's built".*

Yehia: "the parameterliste has columns defining the discipline and the data type..in revit when you create a parameter you can
choose if it's geometric, electronics or etc.. and then define if this is a diameter etc.. this will be columns in the
parameterliste that we read from, and we wanna create our parameters also using these data..can you check?"

**Today**
- The newest Planungsdatenbank here (`C:\Yehia\DatabaseFiles`, 2026-12-08) has no such columns: the Revit block is M Kategorie,
  N Parametername, O Datentyp, P Einheit and Q the Pset. The type comes from O and P ("Data types and units"), and every type the
  import makes is in Revit's discipline Common.
- Revit's dialog has three fields: the discipline, the parameter type, and "Group parameter under", the palette group. The group
  already follows the Parametergruppe, column F (`GroupMap`: Geometrie, Ort, Darstellung and the others each have one of Revit's
  groups).

**What Revit 2027 has** (its API's own list): 160 types in 7 disciplines: Common 24, Structural 46, HVAC 34, Electrical 26,
Piping 17, Energy 11, Infrastructure 2, besides 6 "Mass Equivalent" types without a discipline.
- Each type is in one discipline, but 17 names are in more than one (Velocity, Pressure, Temperature, Power, Density, Volume, Slope,
  Mass, …), so the list needs both columns to say which is meant.
- There's no plain Diameter. In Common a diameter is a Length; the others are Bar Diameter (Structural), Wire Diameter, Conduit
  Size and Cable Tray Size (Electrical), Pipe Size (Piping) and Duct Size (HVAC).
- The add-in can make a shared parameter of any type Revit's dialog offers: Revit takes the type when the parameter is made.

**Recommended**
- Two new columns under "Revit", "Disziplin" and "Parametertyp" (not "Datentyp": O has that title), as drop-down lists with the
  names as Revit's dialog shows them. O and P stay: P is the unit the Excel's values are in, and O still gives the IFC its type.
- An empty Parametertyp keeps today's rule from O and P, so the list can be filled bit by bit.
- The import matches the two names against Revit's own names as it runs, so every type Revit has works, and against the English
  ones. A pair it can't match, or a type that doesn't fit O (Länge on a `[string]`), is listed and the parameter left out. It's
  never made as another type, as a name always gets the same GUID.
- Values go from P's unit into Revit's, for any unit Revit knows for that type; today only m, cm, mm, m², m³ and °.
- A parameter already in a model or a family keeps its type: Revit can't change it. The import lists where the model's type
  differs from the list's; changing one (delete and make again) is a step of its own, not part of P8.

**The other sessions**
- Studio: its master file has to give each parameter the same type, as the link and the import make the same parameter (one
  GUID). It maps O and P today (`RevitSharedParameterFile`).
- The IFC export: a type other than text, integer, length, number, yes/no and URL needs its IFC type (MH-PSETS.md, section 3).
  Until then the IFC's Pset file lists it and leaves it out, as it does today.

**Open (Yehia's)**, answered on 2026-12-19 (Yehia: "We use German only. 2. You should build it, for testing you can add the
two columns yourself in the excel sheet but make a fall back…"):
- Does everyone run Revit in German? Yes: the names are matched against Revit's German ones only, with no English table.
- The titles and the place of the two columns, with the manager: "Disziplin" and "Parametertyp" under "Revit", found by their
  titles wherever they stand. The test copy has them in R and S, after the Pset.
- Build now or later: now, against a copy of the workbook with the two columns, and a workbook without them works as before.

### P8: what's built (2026-12-19 to 2026-12-22)

The first version (2026-12-19) had two new columns, "Disziplin" and "Parametertyp", in German only. Yehia, the same day: "in
revit when you want to create a new shared parameter, it asks you teh discipline … then based on the chosen discipline the Data
type field changes … since we have a data type column, then we should use that one and remove one column, which is the
parametertyp but retain the column of discipline … Please make it accept english or german". And on the plan: "You mention
parameters not getting created if their data type is not found in a discipline, I would like you to create them in that case as
common, data type text."

And, for both versions: "make a fall back that if the addin couldn't find the two columns it falls back to how it was so that
colleagues already working with the addin when they get the update and the excel they work with hasn't added the columns yet
resumes working".

**The columns** (`ParameterList`)
- O "Datentyp" fills Revit's "Data type" field, and a new column "Disziplin" under "Revit" its "Discipline" field. With the name,
  these are the fields of Revit's shared parameter dialog.
- Both in English or German, whatever language Revit runs in, case ignored. The names are Revit's own (`RevitTypeNames`, 181 ids),
  from the files Revit 2024, 2026 and 2027 install (`Revit Schemas <year>\Localization\spec`).
- Datentyp in brackets is the list's own code, exactly as before: `[string]`, `[integer]`, `[double]`, `[boolean]`, `[url]`,
  `[date]`, `[gpx]`, with the type from O and P. Without brackets it's one of Revit's data types, but `string`, `double`, `boolean`,
  `date` and `gpx` stay codes. An empty one is a problem, as before.
- An empty Disziplin is Allgemein, as Revit's dialog starts with it. Beside one of the list's own codes a Disziplin changes nothing;
  one line names the rows where it's filled all the same (Allgemein passes). A Disziplin under "Datenbank" only is said too.
- **The fallback.** Without the Disziplin column, and for every row with a code, everything is as before. While no row names one of
  Revit's data types, Revit's types aren't even read.

**Choosing the type** (`RevitTypeCatalog`, `UnitSymbols`, `ListedTypes`: no Revit in them, under tests)
- Revit's types are read once per import (`RevitTypesFromRevit`), each with its discipline, names and units. A measure Revit has no
  discipline for counts as Allgemein's: its documentation names none for the six "Entsprechende Masse" types of 2027.
- **Not found under its discipline: Allgemein / Text**, and listed. That's an unknown Disziplin, a type of another discipline, an
  unknown name, or a name the discipline has twice. The line says what Revit has: its disciplines, or the one that has the type, or
  the discipline's types. As a discipline has up to 46, a load names them once per discipline.
- **Found: always made with that type**, as a parameter's type can't change once it's made. Where its values can't be converted, the
  parameter is made, its values stay out, and that's listed: a measure with no Einheit (`[-]` or empty) or one Revit hasn't for it,
  with Revit's units for the type; and a type that holds an element of the model (Material, Bild, …).
- The list's own units mean the same under every type: `[m]`, `[cm]`, `[mm]`, `[m²]` or `[m2]`, `[m³]` or `[m3]`, `[°]` or `[grad]`,
  `[N]`, `[kN]`, `[kg]`, `[t]`. So `[t]` is a mass: a Last in `[t]` gets no value and is listed. Revit's metric ton as a force is
  `[Tf]`.
- Any other Einheit goes by the symbol Revit shows for one of the type's units: `[kVA]`, `[N/mm²]`, … Upper and lower case don't
  matter while one unit alone fits, but an m at the start does, as `[mPa]` isn't MPa. Spaces never matter.
- Revit's US ton is never taken: Revit calls it T and Tons, and Tonnen in German. A few symbols go by the language Revit runs in, as
  RPM, which is 1/min in German, or gon, which is "grad" in English. Where the running Revit hasn't the symbol, the row is listed.
- If Revit's types can't be read at all, every row naming one is made as Allgemein / Text, with one problem.
- Revit shows no symbol for the units of Infrastruktur / Stationen, so `[m]` is taken for its metres (since the guard).

**A type Revit can't read back** (`TypeTrials`, `TypeTrialFile`: the guard, 2026-12-22)
- Revit writes a parameter of any of its types into a shared parameter file, but it can't read every type back, and one such is
  enough: it doesn't open the file at all ("Error in readParamDatabase"), and every later run fails on that file, with any workbook.
  Seen with all 166 types in one file.
- Eight types are so in Revit 2027, as the guard found in the walk: Allgemein's Planlänge (`PAPER LENGTH`), Planlänge (Dezimalzahl)
  (`PEN SIZE`) and Grundstückskante (`SITE_ANGLE`), and Tragwerk's Lastskala (`FORCE_SCALE`), Streckenlastskala
  (`LINEAR_FORCE_SCALE`), Flächenlastskala (`AREA_FORCE_SCALE`), Momentskala (`MOMENT_SCALE`) and Lineare Momentskala
  (`LINEAR_MOMENT_SCALE`). The other 158 come back as they were written. Revit 2024 and 2026 haven't been tried, and needn't be for
  now: the import tries each type itself in whatever version it runs, and for the database only Revit 2027 counts (under "Open").
- So each type a row names is tried first, once in a Revit session: a parameter of it goes into a throwaway file, and Revit opens that
  again. A type that doesn't come back is made as Allgemein / Text and listed, like one Revit hasn't.
- A parameter keeps Text for good, so a type has to fail twice while a text does come back. When not even a text does, it's the
  trial that doesn't work: the type is taken, and tried again with the next workbook.
- The add-in's own file is opened before it's used. When Revit can't read it, the add-in says so and offers a new one, and the old
  one stays beside it as "MH Parameterliste (unreadable).txt". That also covers a file from a newer Revit, with a type an older one
  doesn't know: the three years share the file.
- Should Revit still not be able to open the file once new parameters are in it, whatever the reason, it goes back to what it was, and
  the message says so. An error in the menu's "Add Excel…" is shown like the others now.
- A workbook that names none of Revit's types tries nothing.

**Making and filling**
- A new parameter is made with the chosen type: `ParamMetaData.Spec`, and `DataTypeRevit` is `Spec ?? SpecMap(Datatype, Unit)`.
- One that's there keeps its type, in the shared parameter file and in the model, as Revit can't change it. One dialog lists each
  whose type in the file differs from the list's. A new name makes a new parameter.
- Values go in by the type the model's parameter has (`ParamMetaData.ValueFor`), an element's and a material's alike: `[m]` into the
  Länge from before as into a Rohrdimension. One that type can't take isn't written, and is listed.
- `[double]` in `[N]` and `[kN]` makes Last, and in `[kg]` and `[t]` Masse, as the IFC session asked. It was a plain number; today's
  list has none.

**The IFC's Pset file** (`IfcPsetFile`) takes a measure's type from its Einheit, for a `[double]` and for one of Revit's alike, by the
IFC session's table (MH-PSETS.md, section 3): `[m]`, `[mm]`, `[cm]` Length; `[m²]` Area; `[m³]` Volume; `[°]` PlaneAngle; `[N]`, `[kN]`
Force; `[kg]`, `[t]` Mass. Any other unit, such as `[kVA]`, is left out and listed until both sides add it; so is a measure without
an Einheit Revit has for it. One made as Allgemein / Text is Text.

**Compare with Excel** goes by the chosen types too, and so does **the database link** since its step 17 (DATABASE_LINK.md, built on
2026-12-22).

**Wrong before, and fixed on the way**
- A number was converted for the list's type even when the model's parameter had another, and went in wrong, unseen.
- "Ja" went into a yes/no parameter as No, and Compare called "Ja" and "Nein" the same.
- A material's `[double]` in `[m]` went in as feet. Today's Materialdatenbank has none.

**Checks**
- 1666 tests pass without LocalDB (1445 before P8). 2024, 2026 and 2027 compile. Installed in 2027 only, on 2026-12-22.
- Reviewed twice: the first review's findings are fixed, and the second had none that stops it. Two small changes after it (the
  IFC's rule for a measure without a usable Einheit, and a discipline's types named once) were looked at on their own, with one
  message to word better. That one and row 110's are corrected, under tests.
- The units, once the IFC session had found two taken for others (its A9, 2026-12-22): the add-in's own lookup, run on every measure
  of Revit 2024, 2026 and 2027 with all its units, as an English and as a German Revit shows them. Wrong before, and not listed:
  `[grad]` was the gradian in an English Revit, so 90 went in as 81°; `[t]` with Last or Gewicht and `[T]` with Masse were the US
  ton, as was `[Tonnen]` in a German Revit; and `[mPa]` was MPa. Now none of the list's units finds another than it means. This and
  the measures without a discipline were reviewed on their own, with nothing left open.
- The guard, on its own (2026-12-22): 1686 tests pass, and the three years compile. Reviewed: an error in the menu's "Add Excel…"
  didn't get to the user, and a file that couldn't be put back hid Revit's own message. Both fixed. Installed in 2027 the same day.
  The trial itself and the new dialog worked in the walk's step 6.
- The add-in's own reader, on dumps of the workbooks, with all of Revit 2027's types: the original gives the same ten lines as
  before (row 101, and nine names their Pset has twice), and Revit's types aren't read. The test copy gives what the table says.

**The test copy:** `C:\Yehia\DatabaseFiles\Planungsdatenbank - P8 test 2.xlsx` (2026-12-22): Planungsdatenbank.xlsx of 2026-12-08 with
R "Disziplin" under "Revit" and ten rows changed. "Planungsdatenbank - P8 test.xlsx" there has the first version's two columns.

| Row | Parameter                    | Datentyp       | Einheit | Disziplin  | Made as                  | In BT-1101-01                      |
|-----|------------------------------|----------------|---------|------------|--------------------------|------------------------------------|
| 115 | `BAU-GEO-Dicke`              | Länge          | [m]     |            | Allgemein / Länge        | empty ([Modeller])                 |
| 116 | `BAU-GEO-Breite`             | Length         | [m]     | Common     | Allgemein / Länge        | empty (-)                          |
| 117 | `BAU-GEO-Durchmesser`        | Pipe Size      | [m]     | Piping     | Rohre / Rohrdimension    | 33 m                               |
| 121 | `BAU-SPE-Betonstahl Mat-Nr.` | Apparent Power | [kVA]   | Electrical | Elektro / Scheinleistung | 51 kVA                             |
| 109 | `BAU-KAT-Bauteilnummer`      | Ganzzahl       | [-]     | Allgemein  | Allgemein / Ganzzahl     | 1101                               |
| 105 | `BAU-KAT-Bauteilkategorie`   | Text           | [-]     |            | Allgemein / Text         | Bauteil                            |
| 110 | `BAU-KAT-Bauteilunternummer` | Mass           | [-]     | Structural | Tragwerk / Masse         | empty: no Einheit, listed          |
| 119 | `BAU-SPE-Bewehrung`          | Bar Diameter   | [-]     |            | Allgemein / Text         | bewehrt; Tragwerk's type, listed   |
| 107 | `BAU-KAT-Bauteil`            | Zeichenkette   | [-]     |            | Allgemein / Text         | Bodenplatte; no such type, listed  |
| 44  | `MAT-KAT-Materialnummer`     | Integer        | [-]     |            | Allgemein / Ganzzahl     | 31, on its material                |

**The types workbook:** `C:\Yehia\DatabaseFiles\Planungsdatenbank - P8 all types.xlsx` (2026-12-22), each of Revit 2027's 166 data
types once (Yehia: "You can fill in the whole file"). It's for Revit's own codes, which Studio's master file needs: loading it puts
a parameter of each type into the add-in's shared parameter file, and nothing into the model.
- The names are `TYP-<discipline>-Test <data type>`, as `TYP-TRA-Test Masse`: no real parameter's, old or new.
- The Parameter-ID row holds Revit's id for the type. The import makes it the parameter's description, so the file itself says which
  type each code is for.
- Its one row, `BT-9999-01`, has a value for each type but the four that hold an element (Bild, Füllmuster, Material,
  Lastklassifizierung).
- It has no Psets, so loading it leaves the IFC's Pset file without property sets until another workbook is loaded.
- Checked with the add-in's own reader, as in an English and in a German Revit: all 166 get the type they name.
- Loaded in Revit 2027 on 2026-12-22: the message listed the four types that hold an element and row 169 (Stationen, for its `[m]`).
  Revit wrote all 166 codes into the new file, and then couldn't open it ("A type Revit can't read back").

**The walk** (Revit 2027; Yehia builds and installs)
1. The old `Planungsdatenbank.xlsx`: the message and everything else as before.
2. An existing model with the test copy: the message starts with row 101, as before, and then rows 107, 110 and 119. One dialog lists
   the parameters that keep the file's type: Durchmesser (Länge), Bauteilunternummer (Ganzzahl) and Betonstahl Mat-Nr. (Text). Their
   values still go in right: Durchmesser 33 m, not 33 of another unit, Bauteilunternummer 1 and Betonstahl Mat-Nr. 51.
3. The new types: rename `%LOCALAPPDATA%\MH\RevitTools\MH Parameterliste.txt` and take a model without these parameters. The add-in
   offers "Make a new one". Add Parameters, then open each parameter of the table under Manage > Project Parameters: its Discipline
   and Data type are the table's.
4. BT-1101-01's element there has the table's values. How they show (mm, kVA or VA) is the project's units.
5. The IFC session's walk of I9 fits here (MH-PSETS.md, section 8), as it needs the test copy's property sets.
6. The types Revit can't read back (needs the guard): the types workbook, as the first one after Revit's start. The message lists rows
   6, 15, 23 and 126, the four types that hold an element, and each row whose type "Revit can't read back": 18, 26, 27, 51, 57, 58, 64
   and 74 in 2027. A German Revit adds 8 and 114, for their Einheit. With an unreadable file still there, the add-in then says that
   Revit can't read it: "Make a new one". The menu opens; leave it open. This session reads the types from the new
   `MH Parameterliste.txt`, where they're TEXT.
   **In 2024 and 2026 only before one of them gets the database** (Yehia, 2026-12-23, under "Open"), as each Revit has its own; both have
   the add-in with P8 since 2026-12-22. For each, 6 and then 7, with that file renamed to `MH Parameterliste 2024.txt` and
   `MH Parameterliste 2026.txt`: this session reads them. The three years share the file, and a parameter that's in it keeps its type, so
   each run has to begin with one without the test parameters. Those two haven't the six "Entsprechende Masse" types, so the message has
   ten lines in an English Revit before any type it can't read back: 6, 8 to 13, 15, 23 and 126.
7. Back to normal, with the menu still open: rename that `MH Parameterliste.txt`, then "Add Excel…" with the usual
   `Planungsdatenbank.xlsx` and "Make a new one": the same parameters with the same GUIDs as before, without the 166. The IFC's
   property sets come from the workbook loaded last too. With the menu closed, the next run would put the 166 into the new file once
   more, as their workbook is still the one that's loaded.

Walked on 2026-12-22 (Yehia: "The walk is done"), 6 and 7 in two rounds, as 7 didn't say yet that the menu has to stay open.

### Order across the sessions
Who starts first doesn't matter: the GUIDs come from the names, so no session waits for another. Only these follow each other:
1. The IFC session's prompt goes out after Yehia's walk of P2 and P3, brought up to date (Yehia, 2026-12-02: "Yes update the prompt
   so I can give it after the walk"): its Psets don't wait for the database link. The database session's was to go out at P4 (Yehia:
   "we finish here until P4 then you modify the prompts accordingly"); it goes out after P2b instead, brought up to date on 2026-12-04
   (Yehia: "continue 2a and 2b so that I can go to the dtabase session"), as P4 can only be walked with Studio's change in dev. It
   went out on 2026-12-04, after P2d was built and installed (Yehia: "I'll now copy the prompt to the database session"). Both
   sessions plan first; their questions come back through Yehia.
2. The manager's workbook: the columns' titles are written in under "The workbook". Studio's Pset and "database only", the IFC's
   Psets and the add-in's "database only" wait for it.
3. Studio's part is in dev before P4. At the office, Studio's release with the prefixed names and the new GUIDs comes before the
   link's, so the office's database never has the old ones. The database session's plan agrees (2026-12-04): one step, built in
   dev on Yehia's word, before P4. It's in dev since 2026-12-04 (its step 22, committed and pushed on 2026-12-05, ProjectsApp
   2c50f22).

## What the other sessions do

**The database session (Studio, MH_Database):**
- Read the Parameterliste into the dictionary, all its columns, the new one too.
- RevitName is the prefixed name for every parameter but Bauteil_ID, which stays `Bauteil_ID`; checked against the sheet's Revit
  column. Suffix names such as
  "Bezeichnung (Material)" go, and the two Material-IDs become `IDE-KAT-Material-ID` and `PRI-MAT-Material-ID`.
- The GUIDs from the rule, in place of the random ones each database makes today. The master shared parameter file then
  has the prefixed names and these GUIDs.
- Database only: no Revit category, so no row in `revit.Parameters`, and not in the master file.
- Each parameter's Pset kept, and a name only once per Pset. A row that breaks it is listed, not refused: its parameter stays (the
  9 of 2026-12-04 until the manager's split).
- Any change to the `revit` views is asked for as usual, under "Needs from the database" in `DATABASE_LINK.md`, once the columns are
  known. `revit.Parameters` already has Name, SetCode, GroupCode and RevitName, which converting old models needs.
- **Its plan** (2026-12-04, planned only, to be built on Yehia's word; its reply came through Yehia). What touches the add-in:
  - RevitName and the GUID are stored side by side, made by one C# rule, as SQL Server can't do NFC and SHA-1 reliably. The GUID
    lock goes, and Catalog → Parameters no longer edits the Revit name.
  - The categories become a list, one row per category. The Pset and "database only" are new columns.
  - The master file goes by O and P, and keeps its groups (per Pset-ID and group). The add-in's own file groups by Parametergruppe;
    a file's groups never reach a model.
  - The doubled rows: the first Parameter-ID wins (Nr 1, Nr 59) and the second is listed, until the manager decides.
  - Dev: backed up, migrated, every Revit name and GUID rewritten, Bauteil_ID's GUID too. Values are kept, as they hang on the
    Parameter-ID. The test parameter "Token" has no prefix, so it stays out of Revit.
  - `revit.ObjectValues` has an element's PRI-BES-Typ, -Beschreibung and -Produktnorm from its main product (Studio's step 18).
    The row's own product cells are only compared, and refused without a Produkt-ID.
  - Dates are text, `2027-03-31`, as the import writes them.
  - Studio can later write the IFC's file beside the master file, with `MH-PSETS.md` as the contract.
- **Built** (2026-12-04, its step 22, in dev MH_Database; committed and pushed on 2026-12-05, ProjectsApp 2c50f22; reported
  through Yehia):
  - RevitName and its GUID by the rule, stored in `dbo.Parameters` (RevitName, SharedParameterGuid) and set by one C# rule on
    every import and edit. The plan's test GUIDs all match. Only a parameter with a Revit category, a set and group, and a name
    Revit takes has a Revit name; of two the rule would name alike, Studio refuses the second and its import leaves it out.
  - Catalog → Parameters shows the Revit name read-only and asks before a save that renames a parameter in Revit (the warning
    asked for, given whether the parameter has values or not). A column N that isn't the rule's is listed; today only Bauteil_ID's row.
  - Migration `20261204185038_RevitViewsNeedTheRevitName`: `revit.Parameters` and `revit.ParameterCategories` take only a
    parameter with a Revit name; `revit.ObjectValues` and `revit.MaterialValues` follow, as they join them.
  - Dev: 116 parameters in `revit.Parameters`, all prefixed, none with a suffix, the two Material-IDs among them, Bauteil_ID with
    the rule's GUID, Token out (deleted from dev on 2026-12-05). Studio rewrites dev's master file when it next starts there. Each Revit name and GUID is there
    once, as in `dbo.Parameters` (a unique index on the GUID) and in the master file's 116 PARAM lines (checked 2026-12-05).
    Six of the 116 have names the sheet no longer gives (under "Open").
  - Data types: one type and unit per parameter, first from I and K; from O and P since 2026-12-05 (the reply), read as the
    add-in reads them: an empty or unknown O leaves the row out, never I instead; an empty P or `[-]` is no unit. A difference
    from I or K is listed in its import's preview ("the Revit one is used"), and so is an empty P where K has a unit ("… so
    there is none"); none today. Its import of today's sheet gives 110 parameters, as before.
  - The doubled rows: the first Parameter-ID stays, the second is listed and left out. Target stays until P4 is installed
    (`DATABASE_LINK.md`, "Needs from the database", item 9); the master file keeps its groups.
  - Waiting for the manager's workbook: the Pset (column Q), "database only", several categories in a cell, and the IFC's file
    beside the master file.
- **Asked on 2026-12-05** (the prompt through Yehia): store column Q as each parameter's Pset as the sheet has it today, list a
  row that breaks the rules under "Psets" and keep it, and send it as `revit.Parameters.Pset`, for P6. Studio needn't write the
  IFC's file: the link does. "Database only" and several categories in a cell still wait for the manager.

**The IFC custom export session:**
- Models carry the prefixed names (from the Excel import, later the link), with the GUIDs from the rule.
- In the IFC each parameter with a Pset goes into that Pset, as a property named with the plain Parametername. No prefixed name
  anywhere in the IFC, Revit's own property sets included.
- It picks the IFC data types for the list's.
- It proposes where material parameters go: the material's property sets or the element's.
- The mapping comes from the Parameterliste now and the database later; it says what it needs, e.g. a file in Revit's user-defined
  property set format, which Studio could write next to the master file.
- **Built: two sources (its I8; reported through Yehia on 2026-12-06):** installed in his Revit 2026 and 2027, not committed. Its
  `MH-PSETS.md` has the texts, section 1 "Two sources: the Excel or the MH database" and section 8 "Two sources (I8)".
  - The choice is kept with the model's copy of the property sets: an optional source in the copy's JSON, none meaning the Excel.
    The tick shows the copy's source, else the Excel; a tick alone changes nothing. Create and Update read the ticked file and
    record its source.
  - It shows the file's path and its header, and uses our missing-file text word for word. "This model's property sets came from
    the Excel (Planungsdatenbank). Update from the file to take those of the MH database instead: …"; "Made on 2026-12-05 10:30
    from the MH database"; the message title "Property sets now from the MH database".
  - The bar compares with the file of the copy's own source, and the report names the source.
  - One change to our list: its old-names check reads the ticked source's file only while the model has no copy; after that, the
    copy's names.
  - Its question, whether the link converts old names too, as its line says "A model set up from the Planungsdatenbank gets
    converted by its import.": not as the import does, answered in the reply (scratchpad `prompts\ifc-reply-2026-12-06.md`,
    corrected for the guard's prefixed names). The link deletes them (P4c), and Add and Apply put in and fill the new ones; one
    a family uses itself becomes the database's parameter, which their check takes for one, not an old name.

## Open

- **P8** (under "P8: what's built"): walked in Revit 2027, the import on 2026-12-22 and the database link's part on 2026-12-26
  (DATABASE_LINK.md, step 17). Still to come: the manager's Disziplin and Revit's names in the real workbook, with more data types than
  these (Yehia, 2026-12-19: "this is a step that requires waiting for the manager to add those data"), and Studio's and the IFC
  export's parts.
  - Both sessions had built the first version already, so each got a prompt that corrects it (2026-12-22): scratchpad
    `prompts\database-p8-2026-12-22.md`, with the list `revit-data-types-2027.tsv`, and `prompts\ifc-p8-2026-12-22.md`. The IFC
    session has answered (MH-PSETS.md, A7 to A9): nothing in its code changes for the new Datentyp. The reply to its A9 is
    `prompts\ifc-reply-2026-12-22.md`. The database session has answered too: its part is in dev, walked by Yehia and committed
    (ProjectsApp ac94609; DATABASE_LINK.md, item 11).
  - Until Studio's master file gives the same types, use Revit's names in test copies only: one GUID with two types clashes where a
    family and a project meet.
  - **Revit's codes for Studio.** Its master file needs the code Revit writes for each type into a shared parameter file (DATATYPE),
    and only Revit can give them. All 166 are read, from the file Revit wrote on 2026-12-22 (scratchpad `scripts\fill-codes.js`;
    `prompts\revit-data-types-2027-all-codes.tsv`). One has a slash: `DISPLACEMENT/DEFLECTION` (Verschiebung/Durchbiegung).
  - **Studio's master file** began with 19 of them, 17 of which are in files Autodesk installs with Revit 2024, 2026 and 2027. Since
    the walk it has 152: all but the eight Revit 2027 can't read back and the six only 2027 has. The eight left Studio's data types
    the same day.
  - **Decided: only Revit 2027 counts for the database, for now** (Yehia to the database session, 2026-12-23: "Ignore revit 2024 and
    2026, the office won't use the database for any of these old models, at least for now"). So a type counts when Revit 2027 has it and
    reads it back, and the release doesn't wait for the walk's step 6 in 2024 and 2026. **Before one of them gets the database,** it's due
    there: 135 of the 152 codes haven't been read in them, and one that can't be makes the master file unreadable there.
  - **The six only 2027 has** ("Entsprechende Masse" and its five variants) may come into Studio now. Revit 2027 wrote their codes and
    read them back in the same walk; the database session has the list with them since 2026-12-24 (scratchpad
    `prompts\revit-data-types-2027-158-codes.tsv`: its own list with those six codes, nothing else changed). Until its migration Studio
    makes them Text, so no sheet should name one before. 2024 and 2026 don't know these types at all. On 2026-12-26 the migration isn't
    started: the database session waits for Yehia's word.
  - **The Excel import in 2024 and 2026** isn't touched by that: a type one of them hasn't, or can't read back, is Text there and the real
    type in 2027, with the same GUID, and it's listed. P8 is installed in both but hasn't run there yet (neither has been opened since,
    seen on 2026-12-26). Suggested: load the usual workbook once in each before the next release, as colleagues work with the import
    there.
  - **For Yehia: zeros in the IFC** (the IFC session's A10, MH-PSETS.md, 2026-12-22). Dicke, Breite, Station, Station von and Station
    bis are 0 m on BT-1101-01's 71 elements in the export of 2026-12-22, though its row has `[Modeller]` or `-` there. The import
    writes no such 0: it only goes through the values a row has. But since P7 the family has every parameter, and a length in a family
    starts at 0, where a text stays empty (not checked in Revit). The export can't tell such a 0 from a Station that is 0. Nothing
    decided.
- **The manager:** the two doubled rows; the parameters with one name and another type; the columns (above); `Bauteil_ID` in column
  N of its row (decision 15).
- **The manager: 9 columns sit on another sheet than their Kategorie says.** In the Objektdatenbank `IDE-KAT-Material-ID` and
  `MAT-KAT-Materialnummer` (listed as Material); in the Materialdatenbank `IDE-KAT-Projekt-ID`, `PRJ-KAT-Projektnummer`,
  `PRJ-KAT-Projektunternummer`, `IDE-DAR-Darstellung-ID`, `REV-DAR-Bezeichnung`, `IDE-DAR-Oberfläche-Ansicht_ID` and
  `IDE-DAR-Oberfläche-Schnitt_ID` (listed as Allgemeines Modell). The import goes by the sheet, as before, but the link and the IFC
  go by the Kategorie, so it should name what's meant, both where both are (`Allgemeines Modell; Material`).
- **Six names differ between dev and the sheet** (the database session, 2026-12-05). The sheet puts these IDs in the IDentifier
  Pset; dev has them under its earlier names:
  - Nr 81, 83 and 84 are `IDE-DAR-Darstellung-ID`, `IDE-DAR-Oberfläche-Ansicht_ID` and `IDE-DAR-Oberfläche-Schnitt_ID` in the
    sheet, `REV-DAR-…` on dev; Nr 114 is `IDE-SPE-Betonstahl Mat.-ID`, on dev `BAU-SPE-Betonstahl Mat.-ID`. Studio's matrix of
    Pset-ID and Parametergruppen-ID doesn't allow IDE with DAR or SPE, so its import leaves these four out (110 parameters, where
    the add-in takes 114).
  - Nr 63 and 76 repeat Nr 59's and Nr 1's names in the sheet (the doubled rows); dev keeps them as `ADR-KAT-Adresse-ID` and
    `STA-KAT-Status_ID`.
  - So the link shows the six as missing on a model set up from the sheet, and the link and the import make two parameters for
    one column. None of the six has a value on dev; 00114 sends one built value (an object's Betonstahl, Studio's step 17).
  - Studio won't allow IDE with DAR or SPE as exceptions (Yehia, 2026-12-05, through the database session), so the sheet has to
    change: Yehia takes the rows to the manager, with the report made for it on 2026-12-05. Best settled before the import's
    release (P5), as models carry the sheet's names after it. The add-in reads the sheet, so it has nothing to change.
- **Later:** the product families in Studio's folders, if they carry the old names. For now they're converted inside each model.

## Log

- **2026-12-02:** Yehia answered the nine questions (recorded above). Planned; the prompts for the database and IFC sessions
  drafted. Nothing built.
- **2026-12-02, later:** Yehia OK'd the plan: GUIDs from the names; the import makes its own shared parameter file and offers a new
  one if it can't find it; the Material-Bauteilliste stays as it is; converting deletes the old parameters with their values, which
  the import writes back. Carrying Bauteil_ID's values over is proposed. The try-out step is dropped and the steps renumbered: P1
  rules, P2 import, P3 converting, P4 link, P5 release.
- **2026-12-02, P1 started** (Yehia: "Yes start"). Bauteil_ID stays as it is: no prefix, never deleted (decision 15), in place of
  carrying its values over.
- **2026-12-02, P1 built** (uncommitted): `ParameterGuids`, `ParameterList` (with `ParameterListRow`, `ParameterListResult`) and the
  Parameterliste's titles in `PlanungsdatenbankLayout`, in `Services\Planungsdatenbank` of the three years, alike but for the year.
  1013 tests pass without the database (77 new); 2024 (Visual Studio's MSBuild), 2026 and 2027 compile, nothing installed. On today's
  workbook: 113 parameters (87 Allgemeines Modell, 26 Material), each with its own GUID; the two doubled rows taken once; one row
  listed, Bauteil_ID's, as its column N still says `IDE-KAT-Bauteil_ID`. Nothing uses it yet: that's P2. A review found no defect;
  on its note, the reader now takes every cell in Unicode's composed form, as the GUID does, so an ü written as u and its two dots
  is the same name as the one ü.
- **2026-12-02, P2 built** (Yehia: "Yes start P2"), uncommitted, as under "P2: what's built". The other tools' names went into
  a step of their own, P2b. 1041 tests pass without the database; 2024 (Visual Studio's MSBuild), 2026 and 2027 compile, nothing
  installed yet; the reader checked on a copy of the office's workbook.
- **2026-12-02, the prompts wait** (Yehia: "I haven't sent the prompts yet btw, we finish here until P4 then yoh modify the prompts
  accordingly if needed"). They're brought up to date at P4; the database session's goes out first thing then.
- **2026-12-02, P2 reviewed**: no defect in the import (see "P2: what's built"). Several categories in one Kategorie cell are
  taken now; 1045 tests pass; the three years compile. Still to install and walk.
- **2026-12-02, P3 built** (Yehia: "Revit is closed, but go on with P3"), uncommitted, as under "P3: what's built", to be walked
  with P2. 1074 tests pass without the database; the three years compile.
- **2026-12-02, P2 and P3 installed** in both 2027 add-in folders (Revit closed). Yehia walks them on 2026-12-03.
- **2026-12-02, the IFC prompt brought up to date** to go out after the walk: what the import makes now, the 9 columns whose sheet and
  Kategorie disagree, several categories in a cell, today's column Q and its clashes, the add-in's shared parameter file, and the
  offer to write Revit's IFC property set file from the Parameterliste if that session wants it.
- **2026-12-02, P3 reviewed and fixed**: after a deletion every row and the materials are written (only the chosen rows were);
  families load back keeping the project's type values (they were reset); nothing unlisted is ever deleted; the question's
  details hold every name; a family that fails is said and the rest go on. 1077 tests pass; the three years compile.
- **2026-12-03, installed again for the walk** (Yehia: "I will do the walkthrough now, can you install the 2027 build?"). Both
  2027 add-in folders held the released 5.3.1.0 again (48 files, its DLL of 2026-11-25), not the build of the night before:
  something had installed it since. The build went back in (65 files in each, the DLL the same as built). 1077 tests pass.
- **2026-12-03, the walk's first finding** (Yehia: "Corresponding button not found. Parameter name: defaultButton error aftet
  picking the planungsdatenbank"): the question offering a new shared parameter file set its default button, "Make a new one",
  before it had that button, and Revit throws then. Fixed in the three years: the default is set once the link is added. A new
  test reads every dialog of the three add-ins for a default button set too early (`DialogDefaultButtonTests`): only this one
  was. 1093 tests pass; the three years compile; 2027 installed again (Revit closed). The walk starts again from P2's step 2.
- **2026-12-03, P2 and P3 walked** (Yehia: "I walked P2 and P3, works fine"). The IFC session's prompt goes out now (Yehia: "I will
  now go to the Ifc custom export with the prompt"); the database session's still waits for P4. Next here: P2b, then P4.
- **2026-12-03, the IFC session's reply** (`MH-PSETS.md`, OK'd by Yehia the same day and built there, waiting for its walk): its
  questions A1 and A2 are for this session (Yehia: "Are you expecting to implement A1 and A2 after the ifc session is done? And
  what are they?"). They became P2c, before P2b (Yehia: "Go ahead do them now"). The IFC export's walk needs P2c's file.
- **2026-12-03, P2c built and reviewed**: the review found nothing critical or high; its fixes are in (see "P2c: what's built").
  1168 tests pass; the three years compile; the file from that day's workbook is the same after the fixes, and the IFC export's
  reader still reads it with no problem. Installed in 2027 the same evening (Yehia: "Revit is closed"): both add-in folders hold
  the build. The answers to A1 and A2 for the IFC session are drafted for Yehia to pass on.
- **2026-12-04, the 9 rows left out of the IFC** (Yehia, after the IFC session finished: the same name in another
  Parametergruppe "is acceptable", "the ParameterListe worksheet is the source of truth"): they're no clash in Revit, only in the
  IFC, where a property is its Pset and its plain name, so the five Ordner of Produktinformation would be one name five times
  (decision 6). A report for the manager went to Yehia as a file ("Parameterliste - same name in one Pset.xlsx", from a copy of
  that day's workbook, unchanged since 2026-12-03): the 3 names and their 12 rows, each row's column in the data sheets (the
  Ordner and link in the Produktdatenbank, AA to AJ; Kategorie in the Materialdatenbank, W and Z), column Q split by group for
  the 50 rows of Produktinformation and Material, the 9 columns on another sheet than their Kategorie, `Bauteil_ID` in column N
  and the two rows listed twice. The 129 columns of the 10 data sheets are all in the Parameterliste, once per sheet.
- **2026-12-04, P2b built and reviewed** (Yehia: "continue 2a and 2b so that I can go to the dtabase session", read as P2c's walk
  and P2b; then "Go with your recommended and explain more please"), uncommitted, as under "P2b: what's built". Typ,
  Beschreibung and Norm became the product's, not BAU-SPE's as proposed: the workbook has the product's columns on the
  Objektdatenbank, `[ET]` on an Einbauteil's row, and no column for BAU-SPE-Typ or -Norm. The tools that remove parameters and
  the code nothing runs are left as they are ("Names written into the code"). 1209 tests pass without the database; 2024
  (Visual Studio's MSBuild), 2026 and 2027 compile; nothing installed yet.
- **2026-12-04, P2d planned** (Yehia: "Why are we making schedules btw? I thought Psets were enough, also can you replace any
  feature we have that uses Bauteilnummer as the unique is with Bauteil_ID?"). Nothing makes Revit schedules: "the schedule"
  was this plan's word for the Einbauteile table (Tabelle erstellen), now "the table". Of the tools that run, only Hide Elements
  and the table go by the Bauteilnummer; the import, the materials and the link go by the Bauteil_ID already. Planned as under
  "P2d: the plan", with two questions; nothing built.
- **2026-12-04, P2d built and reviewed** (Yehia: "1. Don't look at ET-3333-01, I added some rows randomly, only rely on the first
  added row, the BT-1101-01 (I think) 2. Build P2d if P2c is built, do 1a"), uncommitted, as under "P2d: what's built". P2c was
  built, so P2d went ahead with 1a: the table's first column is the Bauteil_ID. The second question wasn't answered: built as 2a,
  an element without a Bauteil_ID goes by its Bauteilnummer; Bauteil_ID only would be one line in `PrefixedNames.KeyOf`. The
  product's Typ, Beschreibung and Norm were checked again on BT-1101-01 alone and hold (`bes` in PRI-BES-Beschreibung, `-` in
  BAU-SPE-Beschreibung); the P2b entry above went by ET-3333-01's `[ET]` cells. The review found nothing critical or high; Hide
  Elements now ignores case, as the import does. 1221 tests pass without the database; 2024 (Visual Studio's MSBuild), 2026 and
  2027 compile; nothing installed yet.
- **2026-12-04, Hide Elements by the Bauteil_ID alone** (Yehia: "Hide elements will use bautielnummer if we chose the
  Material-Bauteilliste or not? If not then always use Bauteil_ID"): it didn't go by the workbook read, so it doesn't take the
  Bauteilnummer any more; the table keeps it for an element without a Bauteil_ID until Yehia says otherwise. 1223 tests pass;
  the three years compile.
- **2026-12-04, installed for the walk** (Yehia: "Yes revit is closed, install and give me the walks"): 2027's Debug build in both
  add-in folders, 65 files each with their subfolders, the same in both and as the build's (the DLL says 5.3.1.0, as this
  branch has no new version; its hash is the build's). The walk: P2c's, then P2d's, which covers P2b.
- **2026-12-04, the table keeps its fallback, and the database prompt goes out** (Yehia: "Keep fallback I'll now copy the prompt to
  the database session"): the table keeps 2a (under "P2d: the plan", "Answers"). The prompt's Einbauteile point went by ET-3333-01's
  `[ET]` cells and said "schedule"; it was rewritten on BT-1101-01 first, asking whether `revit.ObjectValues` will carry an
  element's product values (PRI-BES-Typ, -Beschreibung, -Produktnorm) for the table, and sent to Yehia again.
- **2026-12-04, the database session's plan** (Yehia passed it on: "this is from the database sesion"). It's under "What the other
  sessions do". Its four questions were answered in a reply for Yehia to pass on, checked on a copy of the workbook saved
  2026-12-03:
  1. Data types: O and P for Revit, a difference listed. I and K agree with O and P in all 116 rows. The mapping, unit spellings
     included, is now written under "Data types and units".
  2. The doubled rows: as Studio does now until the manager decides. The add-in reads none of their sheets. Status_ID's Nr 1 has
     no column on any data sheet and Nr 76 is the Produktdatenbank's C; Adresse-ID's Nr 59 is the Firmendatenbank's G and Nr 63
     the Adressen sheet's C.
  3. Several categories: the link goes by `revit.ParameterCategories` from P4, and Target stays until then (under "The database
     link (2027)").
  4. The master file's groups: Studio keeps its own.

  Also asked of it: a warning before an edit that changes a Revit name, and a list of what dev sends to Revit beyond today's
  Parameterliste. Found on the way:
  - BT-1101-01 has no Produkt-ID (Objektdatenbank AF) but `bes` in PRI-BES-Beschreibung. Studio refuses that cell; the Excel
    import writes it.
  - The link compares Bauteil_ID by GUID until P4 (under "The database link (2027)").
- **2026-12-04, P2c, P2b and P2d walked** (Yehia: "The walkthrough for P2c, P2b and P2d is done, everything works perfectly fine,
  commit and push"). The walk showed BT-1101-01's Beschreibung as the product's `bes`, so Typ, Beschreibung and Norm stay
  PRI-BES's. 1223 tests pass without the database; 2024, 2026 and 2027 compile. Committed and pushed on `database-link` the next
  day.
- **2026-12-04, Studio's step in dev** (Yehia passed on the database session's report, asking: "The database session will also
  need to include the additional columns that indicate the Psets correct?"). Built as under "What the other sessions do". On
  Yehia's question: yes. Studio keeps each parameter's Pset and its "database only" mark; both wait for the manager's workbook,
  as column Q still has the 9 clashes and the new column isn't there yet. If the manager fills Q, the Pset needs no new column
  (under "The workbook"); a separate one would be read by its title, by Studio and the add-in alike. Revit has no Psets: until
  Studio writes the IFC's file, the add-in writes it from the workbook (P2c). A reply for the database session went to Yehia.
  Found on the way, on the copy of the workbook saved 2026-12-03 (unchanged since):
  - Today's Parameterliste gives 114 Revit names, and dev has 116. The list has 121 Nrs: 5 without a name (Nr 2, 3, 6, 8 and
    35), and Nr 63 and 76 the second of a doubled name. If the two more on dev are Nr 63 and 76, kept from before, a GUID would
    be in `revit.Parameters` twice. The add-in refuses a master file that has a GUID twice ("has the GUID … twice"), and then
    Check parameters can add none ("Needs the master shared parameter file"). The reply asks which two they are.
  - Data types: the reply asks Studio to go by O and P for Revit too, as the add-in does, so one GUID never gets two types.
  - The views: `RevitViews.sql` takes Studio's two filters in P4.
- **2026-12-05, the database session's answer** (Yehia passed it on). 1. Studio takes the Revit types from O and P now, read as
  the add-in reads them (checked: `ParameterList` also leaves a row out whose O is empty or unknown). 2. Not two extra: dev has
  six names the sheet doesn't give and the sheet four that dev doesn't (116 − 6 + 4 = 114), under "Open". No GUID is doubled:
  each Revit name and GUID is once in `revit.Parameters`, `dbo.Parameters` and the master file, so the guess above was wrong.
  Checked on the copy of the workbook: the six rows are as it says, all `[integer]` or `[string]`, Allgemeines Modell, in
  IDentifier. 3. The Pset and "database only" wait for the manager's workbook, agreed.
- **2026-12-05, the six names go to the manager** (Yehia: "For now leave this point open until I discusss with the manager but
  give me a .md pointing at the conflicted rows and the parameters that make this issue with a small description. Proceed with
  P4."). The .md went to Yehia. The database session's final report replaced its earlier note: step 22 is committed and pushed
  (ProjectsApp 2c50f22); an empty P where K has a unit is listed too; "Token" is deleted from dev; and Studio won't allow IDE
  with DAR or SPE as exceptions (Yehia), who takes the rows to the manager. So the sheet has to change (under "Open"); the .md
  says so now.
- **2026-12-05, P4 built** (Yehia: "Proceed with P4."), as under "P4: what's built", but for converting in Check parameters,
  asked under "Open". 1233 tests pass without the database; 2024, 2026 and 2027 compile; nothing installed yet. Studio can drop
  Target once P4 is installed (`DATABASE_LINK.md`, "Needs from the database", item 9).
- **2026-12-05, converting stays with the Excel import.** Yehia asked whether the link should convert old names for now and lose
  the feature once the office uses the link. Recommended not to: the link can't tell 5.3.x's old names, as the import works them
  out from the workbook's columns and the sets' full names, which the database doesn't send; and converting deletes values the
  database may not have. Yehia: "Then add the hint and leave the import to excel." Built: the hint, as under "P4: what's built".
  1235 tests pass without the database; 2024, 2026 and 2027 compile; nothing installed yet.
- **2026-12-05, Psets from today's column Q** (Yehia: "we will use the Psets in the excel currently avaloibale and we will want the
  link to apply that change so that the ifc session can read from it in the future, if the manager changes the column, this will
  be an easy fix correct?"). The prompt for the database session asks for `revit.Parameters.Pset` (above); the link's part is P6.
  Answered: new values in the column need no change anywhere, only a new import in Studio (and the Excel import reads them at
  once); a new title or another column changes the one title each import looks for.
- **2026-12-05, P4's walk, point 5 seen.** On a model 5.3.x imported into, Check parameters shows the hint: “Bauteil”,
  “Bauteilgruppe”, “Bauteilnummer” and 12 more (Yehia's screenshot: "This message appears, which indicates that therere old
  parameters and they are being detected"). He asked whether a conflict keeps Replace away. It doesn't: Replace only swaps a
  parameter of exactly a database parameter's name, and old names are the import's to convert, as decided above. Points 1 to 4
  aren't reported yet.
- **2026-12-05, P4c: the link deletes the old names.** Yehia: "How about this, the database link doesnt need to know if typ is
  either PRI-BES-Typ or MAT-SON-Typ, it jsut needs to know that Typ is an old parameter, becuase it doesnt have the prefix and
  happens to be in our parameters list, then offers it for deletion, same applies for any old parameter...and so we can make the
  link delete old parameters and go through the same window and logic as step 16 so we can test step 16?" Planned: a button
  beside the hint; the model's own project parameters only (families stay the import's); Replace's questions and step 16's list
  in delete words; then Add and Apply. Yehia: "Yes, build it". Built and reviewed as under "P4c: what's built": 1276 tests pass
  without the database; 2024, 2026 and 2027 compile; not installed yet.
- **2026-12-05, the Psets are in the database** (the database session's report, through Yehia): `DATABASE_LINK.md`'s item 10 is
  built, in dev, walked by Yehia, committed and pushed (ProjectsApp 3da2724, `20261205104219_AddParameterPset`):
  `dbo.Parameters.Pset`, and `revit.Parameters` gives `Pset` and the Parameter-ID as `Code`, to be read `ORDER BY Code`. On dev
  110 of the 116 rows have one; Studio's preview lists the same 9 clashes as P2c's file. Studio doesn't check two of our rules
  (a `[double]` in a unit the IFC has no type for; a name starting with `#` or `PropertySet:`), which changes nothing on today's
  sheet. Studio doesn't write a Pset file, and the Pset is read-only there for now.
- **2026-12-05, who makes the database's Psets.** Yehia: "the Pset creation from the database link, should the link do it or the
  ifc custom export session? If it's the custom export session I need you to create a prompt to inform the session about this
  and that it should add the database link as an option, so that in the Pset tab in the IFC navigator window there should be two
  checkboxes, one is always ticked, one of the checkboxes selects the Pset creation from excel and the other selects the Pset
  creation from the database". Recommended the link, as under "The database link (2027)". The tick boxes are the IFC session's
  either way, so a prompt for it is drafted on that basis (scratchpad `prompts\ifc-psets-from-database-2026-12-05.md`), reading
  "one is always ticked" as exactly one at a time, Excel until someone picks the database.
- **2026-12-05, families too.** Yehia: "Please make it so it deletes also family parameters, values can always be replaced
  because we have the data either in the excel or database." Planned as under "P4c: families too"; waiting for his OK.
- **2026-12-05, both built.** Yehia asked "What's P6?" (answered: the link writes the IFC's Pset file from the database), then:
  "Build both now". Built: the families as under "P4c: families too", P6 as under "P6: what's built". Reviewed, and its fixes
  in; 1302 tests pass without the database; 2024, 2026 and 2027 compile; the dialog drawn off screen with families. Not
  installed, walked or committed. Put to Yehia: a manufacturer's family with a Bauteil_ID loses its own parameters of a
  database name too.
- **2026-12-06, the guard.** On the review's point that a family's old parameter can be in its own formulas or dimensions, Yehia:
  "Yes revit is closed and I want you to add a guard but don't skip those parameters, the guard should instead simply rename the
  family parameter and retain the value". Built as under "P4c: families too": renamed "… Familie" (not "(Familie)", as Revit's
  formulas don't read brackets), its values put back in the family's Undo step. Reviewed, and its fixes in; 1328 tests pass;
  2024, 2026 and 2027 compile. Installed in 2027 with everything since P4 (58 files in each add-in folder). Not walked or
  committed.
- **2026-12-06, the IFC session's two sources (I8).** Its report came through Yehia, as under "What the other sessions do". Its
  question, whether the link converts old names too, is answered in the reply drafted for it.
- **2026-12-06, the guard with the database's names.** Yehia: "Pleas just make it rename it to the parameter name with prefix".
  A family's used old parameter now becomes the database's (“Länge” to “PRI-ABM-Länge”), shared with its GUID from the master
  file's copy, instead of "Länge Familie"; its values are put back by that GUID. Built as under "P4c: families too"; reviewed,
  and its fixes in; 1335 tests pass; 2027 compiles. The IFC reply corrected to match. Not installed, walked or committed.
- **2026-12-06, the property sets' changes in the pane.** Yehia: "I'll build and install, a very small thing that needs to be
  added, a section that gives feedback of the Pset, if the Pset has changed for some parameters, it states them..you get it?"
  Built as under "P6: what's built" ("Which property sets changed", walk step 5); reviewed, nothing important; 1347 tests
  pass; 2027 compiles, nothing deployed, as Yehia builds and installs it himself. Not walked or committed.
- **2026-12-08, walked and committed; Done.** Yehia: "Commit and push everything is walked and looks good..we jsut want one
  small thing, in the Pset summary in the pane of the changes, include a check mark, that when pressed confirms that the user
  has acknlowdged the changes, created the Psets in the IFC navigator window..upon pressing the check mark this should remove
  all the summary of changes in the Pset window". Everything since 26e2d8e (P4, P4b, P4c with the families and their guard,
  P6 with the list, DATABASE_LINK.md's steps 15 and 16) committed as 6897f9b and pushed on database-link. Then the list's Done
  button, built as under "P6: what's built" ("Done", walk step 6): a newer file's changes now join the list until Done.
  Reviewed, nothing important; 1350 tests pass; 2027 compiles, nothing deployed. Not walked or committed.
- **2026-12-08, P7.** The empty-cell point brought up after P4's walk; Yehia: "Yes make it add all the parameters, just that it
  doesn't overwrite values if it is empty in excel or has the [Modeller] indication". Built in the three years as under "P7:
  what's built" (`ParametersToAdd`): a Planungsdatenbank's matched element gets every parameter of the Objektdatenbank; the
  values are written as before. Taken off "Open". Reviewed: nothing important but one point, fixed (a family's refusal of one
  parameter now is listed instead of ending the run). 1371 tests pass; 2024, 2026 and 2027 compile, nothing deployed. Not
  walked or committed.
- **2026-12-08, installed in 2027** (Yehia: "build and install everything so I can try on one go"): P7 and the Done button, with
  DATABASE_LINK.md's link by the model's name and the deletion list's "Revit: …" (its status log, same day). 58 files in each
  add-in folder, checked against the build. 2024 and 2026 compile only. Not walked or committed.
- **2026-12-08, committed** (Yehia, after walking DATABASE_LINK.md's link by the model's name: "Perfect, works now", then "commit
  and push afterwards"): P7 and the Done button, committed with it on database-link (863116d) and pushed. Neither is walked yet.
- **2026-12-19, walked** (Yehia: "Walk is done all is working well"): the Done button and P7, as installed on 2026-12-08.
- **2026-12-19, checked** (Yehia: "…we wanna create our parameters also using these data..can you check?"): P8, Revit's
  discipline and parameter type from two new columns. Today's workbook doesn't have them yet; Revit 2027's types, Studio's master
  file and the IFC's types were looked at, as under "P8: the check". Not OK'd, nothing built.
- **2026-12-19, committed** (Yehia: "Please commit and push the changes made before you start"): the walk and P8's check, on
  database-link (1ceb1b5), pushed.
- **2026-12-19, P8 built** (Yehia: "We use German only. 2. You should build it, for testing you can add the two columns yourself
  in the excel sheet but make a fall back…"): as under "P8: what's built", with the test copy in `C:\Yehia\DatabaseFiles`.
  1534 tests pass without LocalDB; 2024, 2026 and 2027 compile; reviewed. Nothing deployed. Not walked or committed. The prompts
  for the database and IFC sessions went to Yehia (scratchpad `prompts\database-p8-2026-12-19.md`,
  `prompts\ifc-p8-2026-12-19.md`), and both built their part the same day.
- **2026-12-19, P8 redesigned** (Yehia: "…since we have a data type column, then we should use that one and remove one column,
  which is the parametertyp but retain the column of discipline…", in English or German; then, on the plan: "Start building but with
  one small correction", a data type not found is made "as common, data type text"). The IFC session's answer (MH-PSETS.md, its A3
  to A6) came through Yehia too: its table by the Einheit, and its request for a force or mass type.
- **2026-12-22, P8 rebuilt** as under "P8: what's built", with the test copy "Planungsdatenbank - P8 test 2.xlsx" in
  `C:\Yehia\DatabaseFiles`. 1636 tests pass without LocalDB; 2024, 2026 and 2027 compile; reviewed twice, with the first review's
  findings fixed. Nothing deployed. Not walked or committed. A prompt for each of the two sessions corrects the first (scratchpad
  `prompts\database-p8-2026-12-22.md` with `revit-data-types-2027.tsv`, `prompts\ifc-p8-2026-12-22.md`).
- **2026-12-22, the types workbook** (Yehia, asked whether to make a workbook with every data type, for Revit's codes: "You can fill
  in the whole file"): "Planungsdatenbank - P8 all types.xlsx" in `C:\Yehia\DatabaseFiles`, with its own step in the walk. With it, a
  measure without a discipline in Revit counts as Allgemein's.
- **2026-12-22, the IFC session's answer** (MH-PSETS.md, A7 to A9, through Yehia): nothing in its code changes for the new Datentyp,
  and a material's text under a measure now stays out of the IFC. Its A9 found `[grad]` and `[t]` taken for other units of Revit's.
  Checking every unit of the three years in both languages found `[T]`, `[Tonnen]` and `[mPa]` besides. All fixed in `UnitSymbols`,
  and the tests have Revit's real units now. 1666 tests pass without LocalDB; 2024, 2026 and 2027 compile. Nothing deployed. Not
  walked or committed.
- **2026-12-22, installed in 2027** (Yehia: "build and install"; Revit closed): P8 with the units' fix. 58 files in each add-in
  folder, checked against the build. 2024 and 2026 compile only, and still have the add-in of 2026-12-06. Not walked or committed.
- **2026-12-22, in the walk: "Error in readParamDatabase"** (Yehia: "the excel resading was working fine but now Error in
  readParamDatabase this happened"). It's Revit's own message for a shared parameter file it can't read. With the types workbook Revit
  had just written all its types into a new `MH Parameterliste.txt`; it couldn't open that again, and the usual workbook then failed
  on the same file. The database session had nothing to do with it, and nothing went into the model. All 166 codes are in the file.
- **2026-12-22, the codes sent** to the database session (Yehia: "the shared parameter file from the excel sheet All types has been
  created so you can pass along the emessage to the database session"), directly, with the 19 to use for now (scratchpad
  `prompts\database-codes-2026-12-22.md`). It answered the same day: they're in, and its P8 is in dev.
- **2026-12-22, the guard built** ("A type Revit can't read back"), with Stationen's `[m]`. 1686 tests pass without LocalDB; 2024,
  2026 and 2027 compile; reviewed, with its two findings fixed. Not installed, walked or committed.
- **2026-12-22, the guard installed in 2027** (Yehia: "Build and install"; Revit closed): 58 files in each add-in folder, checked
  against the build. 2024 and 2026 compile only. Not walked or committed. He also asked whether the database link has P8: it hasn't
  (DATABASE_LINK.md, item 11).
- **2026-12-22, walked and committed** (Yehia: "The walk is done, commit and push and start building the database link part"): P8 with
  the guard, on database-link, pushed (bb3ce36). The guard named eight types Revit 2027 can't read back ("A type Revit can't read
  back"); the usual workbook gave its ten lines, and its new parameter file has 66 parameters, as text, whole numbers and lengths.
- **2026-12-22, the database link's part of P8 built** (his same words): DATABASE_LINK.md, step 17, with its own walk. Installed in 2027
  and committed the same day, before that walk (Yehia: "Yes build and install and commit and push").
- **2026-12-22, installed in 2024 and 2026** (Yehia: "Yes build and install both"; no Revit open): the import as it's in 2027, for the
  walk's step 6 there. 90 and 82 files in each add-in folder, checked against the builds, but for `Revit.Addin.2026.dll` under
  `%APPDATA%`: it's there, but couldn't be read, as something held it, probably the antivirus. Revit loads the one in ProgramData, which
  is the build's.
- **2026-12-24, only Revit 2027 counts for the database, for now:** Yehia's word of 2026-12-23, passed on by the database session (also in
  Studio's REVIT_LINK.md, "DATATYPE"). The walk's step 6 in 2024 and 2026, not done there yet, is put off with it. The database session
  got the codes of the six types only 2027 has.
- **2026-12-26, the database link's part walked** (Yehia: "The walks went fine"), in Revit 2027: DATABASE_LINK.md, step 17 and its log.
- **2027-01-02, the release is being prepared** (Yehia: "prepare for an update that I'll do to colleagues, we wanna ship what we built so
  far but without the database link"). The link is hidden in 2027 (DATABASE_LINK.md, "Hidden for now"). All three years compile in the
  release configuration, and the import hasn't changed since 2026-12-22. P5 under "Steps" says what comes before it. In Revit 2027 the
  release build converted a test model that day (its journal: 957 old parameters deleted, 2556 parameters and 1420 values applied).
  The walks in Revit 2024 and 2026 are put off (Yehia: "leave the 2024 and 2026 walks for later..we dont use them in the office now").
  Committed and pushed with this entry.
- **2027-01-02, converting says why the materials got nothing** (Yehia, on "The materials got their 0 values from the workbook again.":
  "what is this?", then "Yes, reword it"). It comes after Delete them, and 0 meant that the model has none of the workbook's materials
  yet: in the test model of 1800-01 they're made afterwards, and it's never saved (Revit's journals of 2026-12-22, 2026-12-26 and that
  day). It now says "The model has none of the workbook's materials yet, so there were no values to write. Use Create Missing
  Materials, then Populate Material Parameters." If they're there and got nothing, it says that, with what couldn't be added
  (`PreviousParameterTexts.MaterialsWritten`, `SeedMaterialParameters.HasAny`; the same in the three years). 1708 tests pass without
  LocalDB, the three years compile in the release configuration, reviewed. Left as it is (low): a workbook without any material gets
  the same text. Installed in Revit 2027 the same day (the release build; 58 files in each add-in folder, checked against it) and walked
  (asked whether the new message shows; Yehia: "Yes, it shows"; Revit's journal has it at 13:59). Committed and pushed with this entry.
  The release builds for 2024 and 2026 were made the same day (Yehia: "build and isntall for the 2024 and 2026 versions the amterial
  message, commit and push") and installed at 14:15, once Revit was closed, as the install script refuses while any Revit is open, whatever
  its year: 168 files in 2024 and 82 in 2026, each the same as built.
- **2027-01-02, released as 5.3.2.0** by Yehia with Release Manager ("Release is out"), for Revit 2024, 2026 and 2027: everything up to P8, with
  the database link hidden. What's still open is under P5.
