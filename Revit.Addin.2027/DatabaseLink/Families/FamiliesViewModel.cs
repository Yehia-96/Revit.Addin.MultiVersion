using MH.RevitTools.Database.Families;
using Revit.Addin._2027.DatabaseLink.Pane;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace Revit.Addin._2027.DatabaseLink.Families
{
    /// <summary>
    /// The pane's Families tab (steps 13 and 14): the families in Studio's product folders, read in the background the first
    /// time the tab opens and with Refresh, searched as you type, and dragged into the view from there. Main thread only.
    /// </summary>
    public sealed class FamiliesViewModel : INotifyPropertyChanged
    {
        private readonly Func<ProductFamilyList> _read;
        private readonly Action<string> _dragIntoRevit;
        private readonly Action _enterPassword;
        private readonly Dispatcher _dispatcher;

        private ProductFamilyList _list;
        private string _readFault;
        private string _searchText = "";
        private bool _wasAsked;
        private bool _readAgain;

        /// <param name="read">Finds the folder that counts and reads what it holds; called off the main thread.</param>
        /// <param name="dragIntoRevit">Hands a family's file to Revit as if dragged from Explorer.</param>
        /// <param name="enterPassword">Asks for the database password, which Studio's settings need; reads again once it's in.</param>
        /// <param name="dispatcher">Revit's main thread.</param>
        public FamiliesViewModel(Func<ProductFamilyList> read, Action<string> dragIntoRevit, Action enterPassword, Dispatcher dispatcher)
        {
            _read = read ?? throw new ArgumentNullException(nameof(read));
            _dragIntoRevit = dragIntoRevit ?? throw new ArgumentNullException(nameof(dragIntoRevit));
            _enterPassword = enterPassword ?? throw new ArgumentNullException(nameof(enterPassword));
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            RefreshCommand = new RelayCommand(Refresh);
            EnterPasswordCommand = new RelayCommand(() => _enterPassword());
            Nodes = new FamilyNodeView[0];
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public ICommand RefreshCommand { get; }

        public ICommand EnterPasswordCommand { get; }

        public IReadOnlyList<FamilyNodeView> Nodes { get; private set; }

        public string SearchText
        {
            get => _searchText;
            set
            {
                string text = value ?? "";
                if (text == _searchText)
                    return;
                _searchText = text;
                ShowList();
            }
        }

        public bool ShowSearchHint => _searchText.Length == 0;

        public bool CanRefresh => !IsReading;

        public bool IsReading { get; private set; }

        /// <summary>"4 families in 3 products.", what the search found, or that the folders are being read.</summary>
        public string SummaryText { get; private set; }

        public bool ShowSummary => SummaryText != null;

        /// <summary>Where the list is from.</summary>
        public string RootText { get; private set; }

        public bool ShowRoot => RootText != null;

        public string ProblemText { get; private set; }

        public bool ShowProblem => ProblemText != null;

        /// <summary>Studio's settings say where the folders are, and this PC doesn't have the database password yet.</summary>
        public bool ShowPasswordButton => !IsReading && _readFault == null && _list != null && _list.NeedsPassword;

        public string DragProblem { get; private set; }

        public bool ShowDragProblem => DragProblem != null;

        /// <summary>Reads the folders the first time the tab is opened; after that, Refresh does.</summary>
        public void EnsureRead()
        {
            if (!_wasAsked)
                Refresh();
        }

        public void Refresh()
        {
            if (IsReading)
            {
                // Asked for while reading, as once the password is entered: the read that's on may have started without it.
                _readAgain = true;
                return;
            }
            _wasAsked = true;
            IsReading = true;
            DragProblem = null;
            ShowList();

            Task.Run(_read)
                .ContinueWith(read => _dispatcher.BeginInvoke(new Action(() => OnRead(read))), TaskScheduler.Default);
        }

        /// <summary>Reads again if the list waited for the database password, which has been entered since, as by signing in.</summary>
        public void RefreshIfWaitingForPassword()
        {
            if (_list != null && _list.NeedsPassword)
                Refresh();
        }

        /// <summary>Hands the family to Revit as a file dragged from Explorer: Revit loads it and lets the person place it.</summary>
        public void Drag(FamilyNodeView family)
        {
            if (family == null || !family.IsFamily)
                return;
            try
            {
                DragProblem = null;
                _dragIntoRevit(family.FullPath);
            }
            catch (FileNotFoundException)
            {
                DragProblem = FamilyListTexts.FileGone(family.FullPath);
            }
            catch (Exception ex)
            {
                // Whatever Revit says against it is for the person to read; it mustn't get into Revit's way.
                DragProblem = FamilyListTexts.NotTaken(ex.Message);
            }
            Raise(nameof(DragProblem));
            Raise(nameof(ShowDragProblem));
        }

        private void OnRead(Task<ProductFamilyList> read)
        {
            IsReading = false;
            _list = read.Status == TaskStatus.RanToCompletion ? read.Result : null;
            _readFault = read.Exception?.GetBaseException().Message;
            ShowList();
            if (_readAgain)
            {
                _readAgain = false;
                Refresh();
            }
        }

        private void ShowList()
        {
            ProductFamilyList shown = _list?.Search(_searchText);
            if (_readFault != null && !IsReading)
            {
                ShowNothing(FamilyListTexts.ReadFailed(_readFault));
            }
            else if (shown == null)
            {
                ShowNothing(null);
                SummaryText = IsReading ? "Reading the product folders…" : null;
            }
            else if (!shown.IsRead)
            {
                ShowNothing(IsReading ? null : shown.Problem);
                SummaryText = IsReading ? "Reading the product folders…" : null;
            }
            else
            {
                Nodes = shown.Companies.Select(company => FamilyNodeView.Company(company, shown.StartsAllOpen)).ToList();
                SummaryText = IsReading ? "Reading the product folders…" : FamilyListTexts.Summary(shown);
                RootText = FamilyListTexts.From(shown);
                ProblemText = null;
            }
            Raise(string.Empty);
        }

        private void ShowNothing(string problem)
        {
            Nodes = new FamilyNodeView[0];
            SummaryText = null;
            RootText = null;
            ProblemText = problem;
        }

        private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
