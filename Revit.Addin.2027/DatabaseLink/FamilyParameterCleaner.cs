using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using MH.RevitTools.Database.Link;
using MH.RevitTools.Database.Parameters;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Revit.Addin._2027.DatabaseLink
{
    /// <summary>
    /// Delete old parameters in the families (P4c, families too; Yehia, 2026-12-05: "Please make it so it deletes also family
    /// parameters, values can always be replaced because we have the data either in the excel or database"). Each family is
    /// opened and its old parameters are removed by their GUIDs. One the family uses itself, in a formula, a dimension or a
    /// nested element, becomes the database's parameter of its name instead, prefix and all, and keeps its values (the guard;
    /// Yehia, 2026-12-06: "the guard should instead simply rename the family parameter and retain the value", then "Pleas just
    /// make it rename it to the parameter name with prefix"). The family is loaded back with the project's type values kept, as
    /// the Excel import does it (<c>Helpers\PreviousParameters</c>, P3), and the renamed ones get the model's values back. Each
    /// family is a step of its own in Revit's Undo. One that fails is named and stays as it was, and the others still go. Called
    /// outside any transaction: Revit opens and loads families only then.
    /// </summary>
    internal static class FamilyParameterCleaner
    {
        private const string CantOpenMasterFile = "Revit couldn't open the copy of the master shared parameter file";

        /// <param name="masterFileCopy">The local copy of the master shared parameter file, which defines the database's parameters.</param>
        /// <param name="parameters">The database's parameters that go to Revit: a used old parameter becomes one of them.</param>
        public static ParameterDeleteResult Remove(Application application, Document document, string masterFileCopy,
            IReadOnlyList<FamilySharedParameters> families, IReadOnlyList<LinkParameter> parameters)
        {
            if (application == null)
                throw new ArgumentNullException(nameof(application));
            if (document == null)
                throw new ArgumentNullException(nameof(document));
            if (families == null || families.Count == 0)
                return new ParameterDeleteResult(null, null);
            if (document.IsReadOnly)
                return ParameterDeleteResult.Failed("The model is open read-only, so no family was changed.");

            // Revit's shared parameter file is the master file's copy once a family needs it, then the user's again.
            string usersFile = application.SharedParametersFilename;
            var targets = new Targets(application, masterFileCopy, parameters);
            ParameterDeleteResult result;
            string restoreProblem;
            try
            {
                result = CleanAll(document, families, targets);
            }
            finally
            {
                restoreProblem = targets.Opened ? MasterFileDefinitions.RestoreUsersFile(application, usersFile) : null;
            }
            return restoreProblem == null ? result : result.WithProblem(restoreProblem);
        }

        private static ParameterDeleteResult CleanAll(Document document, IReadOnlyList<FamilySharedParameters> families, Targets targets)
        {
            var problems = new List<string>();
            var renamed = new List<RenamedFamilyParameter>();
            bool worksetsClosed = SomeWorksetsClosed(document);
            int removed = 0;
            int cleaned = 0;
            foreach (FamilySharedParameters family in families)
            {
                int count = Clean(document, family, targets, worksetsClosed, problems, renamed);
                if (count == 0)
                    continue;
                removed += count;
                cleaned++;
            }
            return new ParameterDeleteResult(null, problems, removed, cleaned, renamed);
        }

        // Elements in a closed workset can't be read, so a renamed instance parameter couldn't get their values back.
        private static bool SomeWorksetsClosed(Document document) =>
            document.IsWorkshared
            && new FilteredWorksetCollector(document).OfKind(WorksetKind.UserWorkset).ToWorksets().Any(workset => !workset.IsOpen);

        // The family changed, loaded back over the project's, and the renamed ones' values put back: how many were removed, 0
        // when none. Whatever goes wrong is this family's problem only: the change in it is undone, and the next family is tried.
        private static int Clean(Document document, FamilySharedParameters item, Targets targets, bool worksetsClosed,
            List<string> problems, List<RenamedFamilyParameter> renamed)
        {
            string name = item.FamilyName.Length > 0 ? item.FamilyName : "The family with id " + item.FamilyId;
            Document familyDocument = null;
            try
            {
                var family = document.GetElement(new ElementId(item.FamilyId)) as Family;
                if (family == null || !family.IsEditable || family.IsInPlace)
                {
                    problems.Add(name + ": it isn't in the model as a loadable family any more; check again.");
                    return 0;
                }

                familyDocument = document.EditFamily(family);
                var change = new FamilyChange(document, familyDocument, name, family.FamilyCategory, targets, worksetsClosed);
                if (!Change(familyDocument, item, name, change, problems))
                    return 0;

                KeptParameterValues values = KeptParameterValues.Read(document, family, change.Renamed);
                string whyNot = LoadBack(document, familyDocument, values, name);
                if (whyNot != null)
                {
                    problems.Add(name + ": " + whyNot + ", so it keeps its old parameters.");
                    return 0;
                }
                problems.AddRange(change.Stayed);
                renamed.AddRange(change.Renamed.Select(kept => new RenamedFamilyParameter(item.FamilyName, kept.OldName, kept.NewName)));
                return change.Removed;
            }
            catch (Exception ex)
            {
                // Such as a family someone else holds in a workshared model. Anything but Revit's refusal is a fault of the
                // add-in's, with its details for the trace. Either way the family's change was undone, or never loaded back.
                if (!RevitErrors.IsRefusal(ex))
                    Trace.WriteLine("[Parameter Tools] Cleaning the family " + name + " failed: " + ex);
                problems.Add(name + ": " + ex.Message.Trim().TrimEnd('.') + ", so it keeps its old parameters.");
                return 0;
            }
            finally
            {
                if (familyDocument != null)
                    Close(familyDocument, name);
                targets.Forget();
            }
        }

        // A category as a BuiltInCategory name, such as OST_GenericModel, for OldParameterTarget; empty when unknown.
        private static string NameOf(Category category) =>
            category == null || category.BuiltInCategory == BuiltInCategory.INVALID ? "" : category.BuiltInCategory.ToString();

        // In the family, each old parameter by its GUID: one the family uses itself becomes the database's, Revit carrying its
        // formulas, dimensions and links over to it; each other one is removed. False when nothing changed, and why is said.
        private static bool Change(
            Document familyDocument, FamilySharedParameters item, string name, FamilyChange change, List<string> problems)
        {
            FamilyManager manager = familyDocument.FamilyManager;
            var guids = new HashSet<Guid>(item.Parameters.Select(parameter => parameter.Guid));
            List<FamilyParameter> old = manager.GetParameters()
                .Where(parameter => parameter.IsShared && guids.Contains(parameter.GUID))
                .ToList();
            if (old.Count == 0)
            {
                problems.Add(name + ": none of them is the family's own; check again.");
                return false;
            }

            FamilyParameterUses uses = FamilyParameterUses.Of(familyDocument);
            using (var transaction = new Transaction(familyDocument, "Remove old MH parameters"))
            {
                if (transaction.Start() != TransactionStatus.Started)
                {
                    problems.Add(name + ": Revit couldn't start the change in the family, so it keeps its old parameters.");
                    return false;
                }
                foreach (FamilyParameter parameter in old)
                {
                    if (uses.Has(parameter))
                        change.Rename(parameter);
                    else
                        change.Remove(parameter);
                }
                if (change.Removed == 0 && change.Renamed.Count == 0)
                {
                    transaction.RollBack();
                    problems.AddRange(change.Stayed);
                    return false;
                }
                if (transaction.Commit() != TransactionStatus.Committed)
                {
                    problems.Add(name + ": Revit didn't keep the change in the family, so it keeps its old parameters.");
                    return false;
                }
            }
            return true;
        }

        // Loads the changed family back over the project's and puts the renamed ones' values back, in one step of Revit's Undo.
        // Null when it went; otherwise why not, and the model is as it was.
        private static string LoadBack(Document document, Document familyDocument, KeptParameterValues values, string name)
        {
            using (var group = new TransactionGroup(document, "Remove old MH parameters: " + name))
            {
                if (group.Start() != TransactionStatus.Started)
                    return "Revit couldn't start loading it back";
                try
                {
                    if (familyDocument.LoadFamily(document, new KeepProjectTypeValues()) == null)
                        return "it couldn't be loaded back";
                    string whyNot = PutBack(document, values);
                    if (whyNot != null)
                        return whyNot;
                    return group.Assimilate() == TransactionStatus.Committed ? null : "Revit didn't keep it loaded back";
                }
                finally
                {
                    // Not assimilated: the load and what was put back are undone together.
                    if (group.GetStatus() == TransactionStatus.Started)
                        RollBack(group, name);
                }
            }
        }

        // Never in the way of why it's undone, which the user is told.
        private static void RollBack(TransactionGroup group, string name)
        {
            try
            {
                group.RollBack();
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[Parameter Tools] Undoing the loading back of the family " + name + " failed: " + ex);
            }
        }

        // The renamed ones' values as they were before the load. Revit's errors, such as an element someone else holds in a
        // workshared model, undo it without a dialog and are said instead.
        private static string PutBack(Document document, KeptParameterValues values)
        {
            if (values.Count == 0)
                return null;
            using (var putBack = new Transaction(document, "Keep the renamed parameters' values"))
            {
                if (putBack.Start() != TransactionStatus.Started)
                    return "Revit couldn't start putting the renamed parameters' values back";
                var errors = new FirstError();
                FailureHandlingOptions options = putBack.GetFailureHandlingOptions();
                options.SetFailuresPreprocessor(errors);
                options.SetClearAfterRollback(true);
                putBack.SetFailureHandlingOptions(options);

                string whyNot = values.PutBack(document);
                if (whyNot != null)
                {
                    putBack.RollBack();
                    return whyNot;
                }
                if (putBack.Commit() == TransactionStatus.Committed)
                    return null;
                return "the renamed parameters' values couldn't be put back" + (errors.Text == null ? "" : " (" + errors.Text + ")");
            }
        }

        // Without saving it: it was loaded back, or it's to stay as it was. One that won't close changes nothing in the model,
        // and Revit closes it when it closes, so what was done still counts.
        private static void Close(Document familyDocument, string name)
        {
            try
            {
                familyDocument.Close(false);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("[Parameter Tools] The family " + name + " couldn't be closed after cleaning: " + ex);
            }
        }

        // What a used old parameter becomes: the database's parameter of its name (OldParameterTarget), as the copy of the master
        // file defines it, so the family's is the one the model and the database know by its GUID. The copy is opened when a
        // family first needs it, and afresh for each family, as the one before was loaded back in between.
        private sealed class Targets
        {
            private readonly Application _application;
            private readonly string _masterFileCopy;
            private readonly IReadOnlyList<LinkParameter> _parameters;
            private Dictionary<Guid, ExternalDefinition> _definitions;
            private string _whyNoFile;

            public Targets(Application application, string masterFileCopy, IReadOnlyList<LinkParameter> parameters)
            {
                _application = application;
                _masterFileCopy = masterFileCopy;
                _parameters = parameters ?? Array.Empty<LinkParameter>();
            }

            /// <summary>Whether Revit's shared parameter file was set to the copy, so the user's is to be put back.</summary>
            public bool Opened { get; private set; }

            // The master file's definition of it; null, and why not, when there's none.
            public ExternalDefinition For(string oldName, string category, out string whyNot)
            {
                OldParameterTarget target = OldParameterTarget.Find(_parameters, oldName, category);
                if (target.Parameter == null)
                {
                    whyNot = target.WhyNot;
                    return null;
                }
                if (_definitions == null && _whyNoFile == null)
                    Open();

                ExternalDefinition definition = null;
                if (_definitions == null)
                    whyNot = _whyNoFile;
                else if (!_definitions.TryGetValue(target.Parameter.Guid, out definition))
                    whyNot = "“" + target.Parameter.RevitName + "” isn't in the master shared parameter file yet";
                else
                    whyNot = null;
                return definition;
            }

            // The next family opens the copy again.
            public void Forget()
            {
                _definitions = null;
                _whyNoFile = null;
            }

            private void Open()
            {
                Opened = true;
                try
                {
                    _definitions = MasterFileDefinitions.Open(_application, _masterFileCopy);
                    if (_definitions == null)
                        _whyNoFile = CantOpenMasterFile;
                }
                catch (Exception ex) when (RevitErrors.IsRefusal(ex))
                {
                    _whyNoFile = CantOpenMasterFile + " (" + ex.Message.Trim().TrimEnd('.') + ")";
                }
            }
        }

        // What was done in one family's transaction: each change in a sub-transaction of its own, so one Revit refuses stays and
        // the others still go.
        private sealed class FamilyChange
        {
            private readonly Document _document;
            private readonly Document _familyDocument;
            private readonly FamilyManager _manager;
            private readonly string _name;
            private readonly Category _category;
            private readonly Targets _targets;
            private readonly bool _worksetsClosed;
            private readonly List<KeptParameter> _renamed = new List<KeptParameter>();
            private readonly List<string> _stayed = new List<string>();

            /// <param name="document">The model, whose binding of the database's parameter counts too.</param>
            /// <param name="category">The family's category in the model.</param>
            public FamilyChange(
                Document document, Document familyDocument, string name, Category category, Targets targets, bool worksetsClosed)
            {
                _document = document;
                _familyDocument = familyDocument;
                _manager = familyDocument.FamilyManager;
                _name = name;
                _category = category;
                _targets = targets;
                _worksetsClosed = worksetsClosed;
            }

            public int Removed { get; private set; }

            public IReadOnlyList<KeptParameter> Renamed => _renamed;

            /// <summary>One sentence for each one that stayed as it was, and why.</summary>
            public IReadOnlyList<string> Stayed => _stayed;

            public void Remove(FamilyParameter parameter)
            {
                string parameterName = parameter.Definition.Name;
                string whyNot = InStep(() => _manager.RemoveParameter(parameter),
                    "as Revit couldn't start its removal", "as Revit didn't keep its removal", "as Revit refused");
                if (whyNot == null)
                    Removed++;
                else
                    _stayed.Add(_name + ": “" + parameterName + "” stays, " + whyNot + ".");
            }

            // The database's parameter of its name now, from the master file, prefix and all; instance or type as it was. An
            // instance parameter stays as it is while worksets are closed: the values of the elements in them couldn't be kept.
            // Whatever keeps it from becoming the database's is said first, so opening the worksets is never asked for nothing.
            public void Rename(FamilyParameter parameter)
            {
                string oldName = parameter.Definition.Name;
                string whyNot;
                ExternalDefinition target = _targets.For(oldName, NameOf(_category), out whyNot);
                if (target != null)
                    whyNot = WhyItCantBecome(parameter, target);
                if (whyNot == null && parameter.IsInstance && _worksetsClosed)
                    whyNot = "the values of elements in closed worksets couldn't be kept. Open all worksets, then delete again";
                if (whyNot == null)
                    whyNot = Replace(parameter, target);
                if (whyNot != null)
                    _stayed.Add(_name + ": “" + oldName + "” stays: the family uses it, and " + whyNot + ".");
            }

            // Revit takes no second parameter of one name or GUID in a family, and the formulas and dimensions that use it need
            // its kind of value: a length stays a length. Null when it can become the database's.
            private string WhyItCantBecome(FamilyParameter parameter, ExternalDefinition target)
            {
                bool hasIt = _manager.GetParameters().Any(each =>
                    (each.IsShared && each.GUID == target.GUID)
                    || string.Equals(each.Definition.Name, target.Name, StringComparison.OrdinalIgnoreCase));
                if (hasIt)
                    return "the family has “" + target.Name + "” already";

                ForgeTypeId kind = parameter.Definition.GetDataType();
                ForgeTypeId targetKind = target.GetDataType();
                if (!SameKind(kind, targetKind))
                    return "“" + target.Name + "” holds another kind of value (" + KindOf(targetKind) + ", not " + KindOf(kind) + ")";
                return OtherBindingInModel(parameter, target);
            }

            // Where the model has the database's parameter on the family's category as the other of instance and type, Revit
            // takes the model's for the family's elements, so the values kept the family's way would have nowhere to go.
            private string OtherBindingInModel(FamilyParameter parameter, ExternalDefinition target)
            {
                SharedParameterElement shared = SharedParameterElement.Lookup(_document, target.GUID);
                InternalDefinition definition = shared == null ? null : shared.GetDefinition();
                var binding = definition == null ? null : _document.ParameterBindings.get_Item(definition) as ElementBinding;
                if (binding == null || _category == null || !binding.Categories.Contains(_category))
                    return null;

                bool modelInstance = binding is InstanceBinding;
                if (modelInstance == parameter.IsInstance)
                    return null;
                return "the model has “" + target.Name + "” as " + (modelInstance ? "an instance" : "a type") + " parameter, the "
                    + "family as " + (parameter.IsInstance ? "an instance" : "a type") + " one";
            }

            // The same kind of value, a version apart or not. Revit's own == on ForgeTypeId isn't asked about null.
            private static bool SameKind(ForgeTypeId kind, ForgeTypeId other) =>
                kind is null || other is null ? kind is null && other is null : kind.NameEquals(other);

            // Revit swaps it in place: the formulas and dimensions that use it use the database's after it. Null when it's done;
            // otherwise why not.
            private string Replace(FamilyParameter parameter, ExternalDefinition target)
            {
                Guid oldGuid = parameter.GUID;
                string oldName = parameter.Definition.Name;
                bool isInstance = parameter.IsInstance;
                ForgeTypeId group = parameter.Definition.GetGroupTypeId();
                string whyNot = InStep(() => _manager.ReplaceParameter(parameter, target, group, isInstance),
                    "Revit couldn't start renaming it", "Revit didn't keep its new name", "Revit refused to rename it");
                if (whyNot == null)
                    _renamed.Add(new KeptParameter(oldGuid, oldName, target.GUID, target.Name, isInstance));
                return whyNot;
            }

            // Revit's own name for the kind, such as Length; its id when Revit has none.
            private static string KindOf(ForgeTypeId kind)
            {
                if (kind is null || string.IsNullOrEmpty(kind.TypeId))
                    return "none";
                try
                {
                    return LabelUtils.GetLabelForSpec(kind);
                }
                catch (Exception ex) when (RevitErrors.IsRefusal(ex))
                {
                    return kind.TypeId;
                }
            }

            // Null when it's done; otherwise why not, in the words given, Revit's own reason after a refusal.
            private string InStep(Action change, string couldNotStart, string notKept, string refused)
            {
                using (var one = new SubTransaction(_familyDocument))
                {
                    if (one.Start() != TransactionStatus.Started)
                        return couldNotStart;
                    try
                    {
                        change();
                        return one.Commit() == TransactionStatus.Committed ? null : notKept;
                    }
                    catch (Exception ex) when (RevitErrors.IsRefusal(ex))
                    {
                        if (one.GetStatus() == TransactionStatus.Started)
                            one.RollBack();
                        return refused + " (" + ex.Message.Trim().TrimEnd('.') + ")";
                    }
                }
            }
        }

        // Revit's first error while the values are put back, which then undoes them without asking; warnings go on as usual.
        private sealed class FirstError : IFailuresPreprocessor
        {
            public string Text { get; private set; }

            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                foreach (FailureMessageAccessor failure in failuresAccessor.GetFailureMessages())
                {
                    if (failure.GetSeverity() != FailureSeverity.Warning && Text == null)
                        Text = failure.GetDescriptionText().Trim().TrimEnd('.');
                }
                return Text == null ? FailureProcessingResult.Continue : FailureProcessingResult.ProceedWithRollBack;
            }
        }

        // Loads the cleaned family over the model's own: the type values the project has stay as they are.
        private sealed class KeepProjectTypeValues : IFamilyLoadOptions
        {
            public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
            {
                overwriteParameterValues = false;
                return true;
            }

            public bool OnSharedFamilyFound(
                Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
            {
                source = FamilySource.Project;
                overwriteParameterValues = false;
                return true;
            }
        }
    }
}
