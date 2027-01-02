using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit.Addin._2026.Helpers;
using Revit.Addin._2026.Services;
using Revit.Addin._2026.Services.Planungsdatenbank;
using Revit.Addin._2026.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using RevitApp = Autodesk.Revit.ApplicationServices.Application;
using TaskDialog = Autodesk.Revit.UI.TaskDialog;
namespace Revit.Addin._2026.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class AddParametersToFamilies : IExternalCommand
    {
        // 🟢 Static fields to store state across command executions
        private static bool _firstRun = true;
        private string _excelFilePath;

        public static string _sharedParamPath;

        // The workbook whose parameters were put into the shared parameter file.
        private static WorkbookFile _seeded;
        // Which reader runs is decided by WorkbookLoader from the workbook itself. This replaces
        // an isNew flag that was never assigned, which made first-run loading and the menu's
        // "Add Excel" button use two different readers.
        // 🟢 This command is designed to be run once per session, so we use a static field to track that
        public Result Execute(ExternalCommandData cdata, ref string message, ElementSet elements)
        {
            UIApplication uiApp = cdata.Application;
            UIDocument uiDoc = uiApp.ActiveUIDocument;
            Document doc = uiDoc.Document;
            RevitApp app = uiApp.Application;

            try
            {
                // Only load files once per Revit session to prevent repeat prompts
                if (_firstRun)
                {

                    string defaultFolderPath = Environment.ExpandEnvironmentVariables(
                        @"%USERPROFILE%\Müller+Hereth GmbH\1761-01 B10-Ulm - Documents\Objektplanung");

                    var openExcel = new OpenFileDialog
                    {
                        Filter = "Excel Files|*.xlsx;*.xlsm;*.xls",
                        Title = "Select Excel File with Parameter Data",
                        InitialDirectory = defaultFolderPath
                    };
                    // _excelFilePath = ExcelParser.GetExcelFilePathOrThrow();
                    _excelFilePath = null;
                    //bool isOpenForRead = ExcelParser.CanOpenForRead(_excelFilePath);
                    if (_excelFilePath is null)
                    {
                        if (openExcel.ShowDialog() != DialogResult.OK)
                        {
                            TaskDialog.Show("Missing File", "You must select an Excel file to continue.");
                            return Result.Cancelled;
                        }
                        _excelFilePath = openExcel.FileName;

                    }

                    WorkbookLoader.Load(_excelFilePath, app);
                    // Silent on a clean load, as before; a problem in the workbook is shown.
                    if (WorkbookLoader.Problems.Count > 0)
                        TaskDialog.Show("Workbook loaded with problems", WorkbookLoader.Summary());

                    // The shared parameter file depends on the workbook, so it comes after it.
                    if (!ChooseSharedParameterFile(app))
                        return Result.Cancelled;
                    SeedDefinitions(app);

                    _firstRun = false;
                }
                else
                {
                    bool readAgain = WorkbookLoader.ReloadIfChanged(app);

                    // The add-in's own file may have gone since; it asks to make a new one.
                    if (!ChooseSharedParameterFile(app))
                        return Result.Cancelled;

                    // Read again here or by the materials command, the workbook can bring parameters the
                    // shared-parameter file has never seen. The add-in's own file gets them every time, as it may be new.
                    if (!ReferenceEquals(_seeded, WorkbookLoader.Loaded) || WorkbookLoader.LoadedFormat == ExcelFormat.Planungsdatenbank)
                        SeedDefinitions(app, sayNothingNew: false);

                    if (readAgain)
                        TaskDialog.Show("Info", "The Excel file has changed, so it was read again.\n\n" + WorkbookLoader.Summary());
                }

                // The menu's selection list is by whatever connects the loaded workbook to the
                // model: Bauteilnummer for the Material-Bauteilliste, Bauteil-ID for the
                // Planungsdatenbank. Keys are normalised the way elements are read (ElementKey).
                ExcelFormat keyFormat = WorkbookLoader.LoadedFormat;
                var selectableKeys = new List<string>();
                var seen = new HashSet<string>(ElementKey.KeyComparer);

                foreach (var raw in ExcelParser.FamilyData.Keys)
                {
                    string key = ElementKey.Normalise(raw, keyFormat);
                    if (key != null)
                    {
                        if (seen.Add(key)) selectableKeys.Add(key);
                    }
                    else
                        System.Diagnostics.Debug.WriteLine(
                            $"[WARN] Unusable {ElementKey.Label(keyFormat)} key in FamilyData: '{raw}'");
                }
                selectableKeys.Sort(ElementKey.NaturalOrder);

                // Create the UI object to show the main menu dialog
                AutoParameterUI ui = new AutoParameterUI(selectableKeys, ElementKey.Label(keyFormat));
                // Flag to track if any work was done
                bool didWork = false;
                // Assign the event handlers for the UI buttons - these will be called when the user interacts with the dialog
                // 🟢 OnAddExcelClicked is triggered when the user clicks the "Add Excel" button
                ui.OnAddExcelClicked = () =>
                {
                    var openExcel = new OpenFileDialog
                    {
                        Filter = "Excel Files|*.xlsx;*.xlsm;*.xls",
                        Title = "Select Excel File with Parameter Data"
                    };
                    if (openExcel.ShowDialog() == DialogResult.OK)
                    {
                        // Caught here, as in the materials' menu: an error in a button of the menu doesn't get to the catch below.
                        try
                        {
                            _excelFilePath = openExcel.FileName;
                            WorkbookLoader.Load(_excelFilePath, app);

                            // Loading here could switch formats, and with them the shared parameter file, and a
                            // workbook brings parameters the file has never seen. Seed them now, or
                            // "Add Parameters" would find no definitions for them.
                            if (ChooseSharedParameterFile(app))
                                SeedDefinitions(app);

                            TaskDialog.Show("Info", WorkbookLoader.Summary());
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"[ERROR] {ex}");
                            TaskDialog.Show("Error", $"Failed to add the Excel file: {ex.Message}");
                        }
                    }
                };
                // 🟢 OnAddSharedParamClicked is triggered when the user clicks the "Add Parameters" button
                ui.OnAutoAddClicked = () =>
                {
                    List<string> keys = ui.SpecificSelection.SelectedKeys;

                    // A model set up by 5.3.x has the old names: they're deleted first, if the user wants (PARAMETER_PREFIXES.md, P3).
                    // They went from every element and material, so then every row is written, and the materials too.
                    bool converted = false;
                    if (WorkbookLoader.LoadedFormat == ExcelFormat.Planungsdatenbank)
                    {
                        PreviousParameterRemoval.Answer answer = PreviousParameterRemoval.Offer(doc, WorkbookLoader.PreviousNames.Keys);
                        if (answer == PreviousParameterRemoval.Answer.Cancelled)
                            return;
                        converted = answer == PreviousParameterRemoval.Answer.Deleted;
                        if (converted)
                            keys = new List<string>(selectableKeys);
                    }

                    ParameterRun run = AddParameters(doc, app, keys, keyFormat);

                    // With the Planungsdatenbank nothing matches until the modellers have entered
                    // the Bauteil_ID on the elements, so say where the connection comes from.
                    string noMatch = keyFormat == ExcelFormat.Planungsdatenbank
                        ? "No matching elements found.\n\nElements are matched by their \"" + ElementKey.BauteilIdParameter +
                          "\" parameter, which must hold the same ID as the Excel row (e.g. BT-1101-01). Elements that don't have " +
                          "it yet get it under Manage > Project Parameters, from the add-in's shared parameter file, " +
                          OwnParameterFile.DefaultPath + "."
                        : "No matching elements found.";
                    TaskDialog.Show("Info", run.Message(noMatch, WorkbookLoader.LoadedDescription));
                    didWork = run.ChangedAnything || converted;

                    if (converted)
                    {
                        var notAdded = new List<string>();
                        int bound;
                        int written = PlanungsdatenbankParameterFile.PopulateMaterials(doc, app, _sharedParamPath, notAdded, out bound);
                        bool inModel = SeedMaterialParameters.HasAny(doc, ExcelParser.MaterialData.Keys);
                        TaskDialog.Show("Materials", PreviousParameterTexts.MaterialsWritten(written, inModel, notAdded));
                    }
                };

                // 🟢 OnUpdateClicked is triggered when the user clicks the "Update" button
                ui.OnRemoveClicked = () =>
                {
                    FamilyNormParameterHelper rmNorm = new FamilyNormParameterHelper(doc);
                    rmNorm.RemoveNormParameterFromAllFamilies();
                    TaskDialog.Show("Info", "Norm parameter removed from families and reloaded into the project.");
                    LoadFamilies.FamilyLoader(doc);

                };
                // Show the dialog to the user
                ui.OnCleanUpClicked = () =>
                {
                    TaskDialog.Show("Info", "Clean");

                    LoadFamilies.FamilyLoader(doc);
                    TaskDialog.Show("Info", "UP");
                };
                ui.ShowDialog();
                selectableKeys.Clear();


                return didWork ? Result.Succeeded : Result.Cancelled;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] {ex}");
                message = ex.Message;
                return Result.Failed;
            }
        }

        // Puts the loaded workbook's parameters into the shared parameter file, and the one elements are matched by. A
        // Planungsdatenbank's get the GUIDs from their names (PARAMETER_PREFIXES.md).
        private static void SeedDefinitions(RevitApp app, bool sayNothingNew = true)
        {
            var definitions = new[]
            {
                ExcelParser.ParameterDefinitions,
                ExcelParser.MaterialParameterDefinitions,
                WorkbookLoader.IdentityDefinitions
            };
            if (WorkbookLoader.LoadedFormat == ExcelFormat.Planungsdatenbank)
                PlanungsdatenbankParameterFile.Seed(app, definitions, _sharedParamPath, sayNothingNew);
            else
                SharedParameterSeeder.EnsureParametersExist(app, definitions, _sharedParamPath, sayNothingNew);
            _seeded = WorkbookLoader.Loaded;
        }

        // The shared parameter file for the loaded workbook: the add-in's own for a Planungsdatenbank (PARAMETER_PREFIXES.md,
        // decision 12), and for the Material-Bauteilliste one the user picks, as it's always been. False when the user cancels.
        private static bool ChooseSharedParameterFile(RevitApp app)
        {
            if (WorkbookLoader.LoadedFormat == ExcelFormat.Planungsdatenbank)
            {
                string own = PlanungsdatenbankParameterFile.Ready(app);
                if (own == null) return false;
                _sharedParamPath = own;
                return true;
            }

            // One picked before stays, though not the add-in's own.
            if (!string.IsNullOrWhiteSpace(_sharedParamPath) && !IsOwnFile(_sharedParamPath)) return true;

            var openTxt = new OpenFileDialog
            {
                Filter = "Text Files|*.txt",
                Title = "Select Shared Parameter File"
            };
            if (openTxt.ShowDialog() != DialogResult.OK)
            {
                TaskDialog.Show("Missing File", "You must select a Shared Parameter file to continue.");
                return false;
            }
            _sharedParamPath = openTxt.FileName;
            return true;
        }

        private static bool IsOwnFile(string path)
        {
            return string.Equals(Path.GetFullPath(path), Path.GetFullPath(OwnParameterFile.DefaultPath), StringComparison.OrdinalIgnoreCase);
        }

        // After a Planungsdatenbank's run Revit has the user's own shared parameter file again; the Material-Bauteilliste's
        // leaves it at the one picked, as it always has, and the materials command takes that one.
        private static ParameterRun AddParameters(Document doc, RevitApp app, List<string> keys, ExcelFormat keyFormat)
        {
            Func<ParameterRun> add = () => SeedProjectElementsParameters.AddParametersToElements(
                doc, ExcelParser.ParameterDefinitions, ExcelParser.FamilyData, app, keys, _sharedParamPath, keyFormat);
            return keyFormat == ExcelFormat.Planungsdatenbank ? PlanungsdatenbankParameterFile.Using(app, add) : add();
        }
    }
}
