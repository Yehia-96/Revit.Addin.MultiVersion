# Prefixed parameter names and IFC Psets

**Status (2026-12-03):** planned and OK'd by Yehia. P1 built and reviewed; P2 and P3 built, reviewed, installed in 2027 and
walked. Nothing committed. The Pset and "database only" parts
also wait for the manager's updated Planungsdatenbank, with the columns under "The workbook". Three sessions take part, each told
by Yehia:
- this one: the add-in, its Excel import in 2024, 2026 and 2027, and the database link in 2027;
- the database session: Studio and MH_Database;
- the IFC custom export session (`C:\Yehia\ProjectsApps\MH.IfcCustomExport`).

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
- From the Revit "Datentyp" and "Einheit" columns, as the import maps them today: `[string]` text, `[integer]` integer, `[double]`
  number (length with `[m]`), `[boolean]` yes/no, `[url]` URL, `[date]` and `[gpx]` text.
- Today's list has only `[-]` and `[m]`.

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
  and onto materials.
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
- The link's Check parameters uses the same code.

### The database link (2027)
- It finds parameters by GUID, so it follows once Studio writes the new names and GUIDs. Nothing changes there.
- Check parameters: on a model with old names the prefixed ones show as Missing, and the old ones match nothing. It gets the
  conversion: "N parameters have old names" → Replace.
- Bauteil_ID counts as there by its name, whatever its GUID, and is never offered for Replace (decision 15).
- The tests' copy of the views (`RevitViews.sql`, the stand-in tables) follows whatever Studio's migration changes.
- Compare with Excel compares by the prefixed names on both sides.

### Names written into the code
They switch, from one list in each year's code:

| Today | Prefixed | Used by |
|---|---|---|
| Bauteil_ID | stays `Bauteil_ID` (decision 15) | matching elements to rows (ElementKey), the link |
| Bauteilnummer | BAU-KAT-Bauteilnummer, else Bauteilnummer | ChangeUnique, ShowByUniqueID, UpdateNewlyAdded, CleanUp. The Material-Bauteilliste's own matching keeps the plain name (decision 13). |
| Material-ID | IDE-KAT-Material-ID | materials |
| Materialname, Materialgruppe | MAT-BES-Materialname, MAT-KAT-Materialgruppe | materials |
| Oberfläche-Ansicht_ID, Oberfläche-Schnitt_ID | IDE-DAR-Oberfläche-Ansicht_ID, IDE-DAR-Oberfläche-Schnitt_ID | fill patterns |
| Norm, Bewehrung | BAU-SPE-Norm, BAU-SPE-Bewehrung | removing Norm from families, ParameterCategoryUnassigner |
| Bauteil, Bauteilgruppe, Teilelement, Norm, Typ, Beschreibung | BAU-KAT-…, BAU-SPE-… | the Einbauteile schedule template |

The library's own (the change list, Compare with Excel) are gone through one by one when built; some are only examples in texts.
Typ and Beschreibung are three each (BAU-SPE, PRI-BES, MAT-…): which the schedule template means is settled when it's built
(BAU-SPE seems right for Einbauteile).

## Steps (this session)

Each starts on Yehia's word and is done once he has walked it (P1 has only tests to show). The manager's workbook isn't needed to
start: today's has everything but the "database only" column, which comes in when it's there.

- **P1. The rules in code** (shared source in the three years, under tests; no Revit, nothing installed): reading the
  Parameterliste, the GUID rule with its test GUIDs, the checks.
- **P2. The import makes prefixed parameters** (the three years, walked in 2027): from the Parameterliste, in its own shared
  parameter file, values by the prefixed names, materials too, the written-in names switched. Walk: on a model without old names,
  the import makes the prefixed parameters with the rule's GUIDs and fills them.
- **P2b. The other tools' names** (the three years): Show by ID, Change Unique, Update newly added and Clean up look for
  `BAU-KAT-Bauteilnummer`, then `Bauteilnummer` (Change Unique fails outright on a model with neither; it's to say so instead);
  the Norm remover and ParameterCategoryUnassigner for the prefixed Norm and Bewehrung; the Einbauteile schedule template gets the
  prefixed names. Split off P2 to keep it small (2026-12-02); which Typ and
  Beschreibung the schedule means is Yehia's to say.
- **P3. Converting a model** (the three years, walked in 2027 on a copy of a real model): the old parameters deleted, Bauteil_ID
  left as it is, then the import fills the new ones.
- **P4. The link** (2027, `database-link`): Check parameters converts too; the library's names; the tests' views, once Studio's
  change is in dev.
- **P5. Release** (Yehia's): the import in the three years together, as a new version. Everyone updates before converting a model,
  as an older version would bring the old names back. The link's part goes out with the link.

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
  values too, as Populate does, since the old ones went from every element and material.
- Not done: schedule columns and view filter rules aren't moved to the new parameters; they lose them, as the question says.
  Families without a placed element that has a Bauteil_ID aren't looked into.

**Walk** (Revit 2027, after the install), on a copy of a model set up with 5.3.x:
1. Add Parameters to Families → the Planungsdatenbank → choose the Bauteile → Add Parameters…
2. The question lists the old parameters: in the model (e.g. `Dicke`, `Beschreibung (Bauteilinformation)`) and in families. Check
   that none of them is someone else's.
3. Delete them. Where Revit would take other elements along, a second question lists them first.
4. The report says how many went from the model and from how many families. The import then writes every row, even with only
   some chosen: an element shows `BAU-GEO-Dicke` with its value and no `Dicke`; Bauteil_ID is still there with its value. A last
   message says how many values the materials got back (`MAT-BES-Materialname` and so on).
5. A type value you had changed in the project, in a family that was cleaned, is still yours.
6. Add Parameters… again: the question doesn't come again.
7. On another copy: Keep them for now adds the new ones beside the old; Cancel changes nothing.

### Order across the sessions
Who starts first doesn't matter: the GUIDs come from the names, so no session waits for another. Only these follow each other:
1. The IFC session's prompt goes out after Yehia's walk of P2 and P3, brought up to date (Yehia, 2026-12-02: "Yes update the prompt
   so I can give it after the walk"): its Psets don't wait for the database link. The database session's goes out at P4, brought up to
   date then (Yehia: "we finish here until P4 then you modify the prompts accordingly"), as P4 can only be walked with Studio's change
   in dev. Both sessions plan first; their questions come back through Yehia.
2. The manager's workbook: the columns' titles are written in under "The workbook". Studio's Pset and "database only", the IFC's
   Psets and the add-in's "database only" wait for it.
3. Studio's part is in dev before P4. At the office, Studio's release with the prefixed names and the new GUIDs comes before the
   link's, so the office's database never has the old ones.

## What the other sessions do

**The database session (Studio, MH_Database):**
- Read the Parameterliste into the dictionary, all its columns, the new one too.
- RevitName is the prefixed name for every parameter but Bauteil_ID, which stays `Bauteil_ID`; checked against the sheet's Revit
  column. Suffix names such as
  "Bezeichnung (Material)" go, and the two Material-IDs become `IDE-KAT-Material-ID` and `PRI-MAT-Material-ID`.
- The GUIDs from the rule, in place of the random ones each database makes today. The master shared parameter file then
  has the prefixed names and these GUIDs.
- Database only: no Revit category, so no row in `revit.Parameters`, and not in the master file.
- Each parameter's Pset kept, and a name only once per Pset.
- Any change to the `revit` views is asked for as usual, under "Needs from the database" in `DATABASE_LINK.md`, once the columns are
  known. `revit.Parameters` already has Name, SetCode, GroupCode and RevitName, which converting old models needs.

**The IFC custom export session:**
- Models carry the prefixed names (from the Excel import, later the link), with the GUIDs from the rule.
- In the IFC each parameter with a Pset goes into that Pset, as a property named with the plain Parametername. No prefixed name
  anywhere in the IFC, Revit's own property sets included.
- It picks the IFC data types for the list's.
- It proposes where material parameters go: the material's property sets or the element's.
- The mapping comes from the Parameterliste now and the database later; it says what it needs, e.g. a file in Revit's user-defined
  property set format, which Studio could write next to the master file.

## Open

- **The manager:** the two doubled rows; the parameters with one name and another type; the columns (above); `Bauteil_ID` in column
  N of its row (decision 15).
- **The manager: 9 columns sit on another sheet than their Kategorie says.** In the Objektdatenbank `IDE-KAT-Material-ID` and
  `MAT-KAT-Materialnummer` (listed as Material); in the Materialdatenbank `IDE-KAT-Projekt-ID`, `PRJ-KAT-Projektnummer`,
  `PRJ-KAT-Projektunternummer`, `IDE-DAR-Darstellung-ID`, `REV-DAR-Bezeichnung`, `IDE-DAR-Oberfläche-Ansicht_ID` and
  `IDE-DAR-Oberfläche-Schnitt_ID` (listed as Allgemeines Modell). The import goes by the sheet, as before, but the link and the IFC
  go by the Kategorie, so it should name what's meant, both where both are (`Allgemeines Modell; Material`).
- **Later:** the product families in Studio's folders, if they carry the old names. For now they're converted inside each model.
- **Empty cells make no parameter** (found 2026-12-03, as it has been since 5.2): the import adds to an element only the parameters
  its row has a value for, as a blank cell is left out of the row so it never blanks what a modeller typed in Revit. In that day's
  workbook BT-1101-01 gets 20 of the Objektdatenbank's 36, the others 12 or 14, and 14 columns are empty in every row (such as
  `BAU-GEO-Dicke`), so no element has them, nor would the IFC. Proposed to Yehia: for a Planungsdatenbank, add all 36 to every
  matched element, empty where the cell is, still never writing a blank over a value; the Material-Bauteilliste already makes
  every column. Open until he decides (Yehia, 2026-12-03: "keep this point open we decide on it later"), and to be brought up once
  P4 is done ("Please do bring it up after we are done with P4"). The same day's question about a family's missing parameters was
  a collapsed group in Family Types: they were there.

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
