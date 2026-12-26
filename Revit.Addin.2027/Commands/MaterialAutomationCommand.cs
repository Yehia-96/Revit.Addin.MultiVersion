using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.ApplicationServices;
using Revit.Addin._2027.Helpers;
using Revit.Addin._2027.Services;
using Revit.Addin._2027.Services.Planungsdatenbank;
using Revit.Addin._2027.UI;
using System;
using System.Collections.Generic;

namespace Revit.Addin._2027.Commands
{
    [Transaction(TransactionMode.Manual)]

    public class MaterialAutomationCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiApp = commandData.Application;
            UIDocument uiDoc = uiApp.ActiveUIDocument;
            Document doc = uiDoc.Document;
            Application app = uiApp.Application;
            string sharedParamPath = app.SharedParametersFilename;

            try
            {
                if (WorkbookLoader.ReloadIfChanged(app))
                    TaskDialog.Show("Info", "The Excel file has changed, so it was read again.\n\n" + WorkbookLoader.Summary());
            }
            catch (InvalidOperationException ex)
            {
                message = ex.Message;
                return Result.Failed;
            }

            var materialsUI = new MaterialsUI
            {
                PopulateMaterialsAction = () =>
                {
                    try
                    {
                        var report = new ImportReport();

                        // A Planungsdatenbank's parameters are in the add-in's own file, and Revit's own setting is put back
                        // afterwards (PARAMETER_PREFIXES.md). The Material-Bauteilliste's are in the one Revit has.
                        bool planungsdatenbank = WorkbookLoader.LoadedFormat == ExcelFormat.Planungsdatenbank;
                        string file = planungsdatenbank ? PlanungsdatenbankParameterFile.Ready(app) : sharedParamPath;
                        if (file == null) return;

                        var notAdded = new List<string>();
                        if (planungsdatenbank)
                        {
                            int bound;
                            report.WrittenValues = PlanungsdatenbankParameterFile.PopulateMaterials(doc, app, file, notAdded, out bound);
                            report.BoundParameters = bound;
                        }
                        else
                        {
                            report.BoundParameters = SeedMaterialParameters.BindSharedParametersToMaterials(
                                doc, app, file, ExcelParser.MaterialParameterDefinitions, notAdded: notAdded);
                            report.WrittenValues = SeedMaterialParameters.ApplyValuesByMaterialName(
                                doc, ExcelParser.MaterialData);
                        }
                        foreach (string problem in notAdded)
                            report.AddWarn("Not added to the materials: " + problem);

                        report.AddInfo($"Shared parameter file: {file}");

                        ReportUi.ShowImportReportTaskDialog(report, "Material Population Report");
                    }
                    catch (Exception ex)
                    {
                        TaskDialog.Show("Error", $"Failed to populate materials: {ex.Message}");
                    }
                },
                CreateMaterialsAction = () =>
                {
                    try
                    {
                        var report = new ImportReport();

                        var creationReport = MaterialCreation.MaterialGeneration(doc);
                        report.WrittenValues = creationReport.WrittenValues;

                        foreach (var info in creationReport.Info) report.AddInfo(info);
                        foreach (var warning in creationReport.Warnings) report.AddWarn(warning);
                        foreach (var error in creationReport.Errors) report.AddError(error);

                        ReportUi.ShowImportReportTaskDialog(report, "Material Creation Report");

                        var reports = MaterialAssignment.AssignMaterialsToElements(doc);
                        ReportUi.ShowImportReportTaskDialog(reports, "Material Assignment");
                    }
                    catch (Exception ex)
                    {
                        TaskDialog.Show("Error", $"Failed to create materials: {ex.Message}");
                    }
                },

               AssignPatternAction = () =>
                {
                    try
                    {
                        var report = MaterialCreation.AssignFillPatterns(doc);
                        ReportUi.ShowImportReportTaskDialog(report, "Material Pattern Assignment Report");
                    }
                    catch (Exception ex)
                    {
                        TaskDialog.Show("Error", $"Failed to assign fill patterns: {ex.Message}");
                    }
                }
            };
            materialsUI.ShowDialog();
            return Result.Succeeded;
        }
    }
}
