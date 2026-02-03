using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperbIN_472.Recipes;
using SimpleSuperbIN_472.Recipes.Steps;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;

namespace SimpleSuperbIN_472.ViewModel
{
    public class RecipeEditorViewModel : NotifyObjectBase, IDisposable
    {
        public override string ModelName { get; set; } = "RecipeEditorViewModel";
        private readonly IMessenger _Messenger;
        private readonly RecipeFactory _RecipeFactory;

        public RecipeEditorViewModel(IMessenger messenger)
        {
            _Messenger = messenger;
            _RecipeFactory = new RecipeFactory();

            CurrentRecipe = new RecipeDefinition { Name = "NewRecipe", Version = "1.0" };
            Steps = new ObservableCollection<RecipeStep>(CurrentRecipe.Steps);

            StepTypeOptions = new ObservableCollection<string>(new[]
            {
                "FlowStep",
                "DelayStep",
                "MoveAxesStep",
                "MotionStep",
                "LaserStep",
                "MovePathStep"
            });
            SelectedStepTypeOption = StepTypeOptions.FirstOrDefault();

            InitializeCommands();

            HookDirtyTracking();
            StatusMessage = "Ready";
        }

        private void InitializeCommands()
        {
            LoadCommand = new RelayCommand(_ => Load(), _ => true);
            SaveCommand = new RelayCommand(_ => Save(), _ => CanSave());
            SaveAsCommand = new RelayCommand(_ => SaveAs(), _ => true);

            AddStepCommand = new RelayCommand(_ => AddStep(), _ => true);
            RemoveStepCommand = new RelayCommand(_ => RemoveSelected(), _ => SelectedStep != null);

            MoveUpCommand = new RelayCommand(_ => MoveSelected(-1), _ => CanMove(-1));
            MoveDownCommand = new RelayCommand(_ => MoveSelected(+1), _ => CanMove(+1));

            ValidateCommand = new RelayCommand(_ => ValidateXaml(), _ => true);
            ApplyCommand = new RelayCommand(_ => ApplyXaml(), _ => IsValid);
        }

        #region Fields & Properties

        private RecipeDefinition _CurrentRecipe;
        public RecipeDefinition CurrentRecipe
        {
            get { return _CurrentRecipe; }
            set { _CurrentRecipe = value; OnPropertyChanged(nameof(CurrentRecipe)); }
        }

        private ObservableCollection<RecipeStep> _Steps;
        public ObservableCollection<RecipeStep> Steps
        {
            get { return _Steps; }
            set { _Steps = value; OnPropertyChanged(nameof(Steps)); }
        }

        private RecipeStep _SelectedStep;
        public RecipeStep SelectedStep
        {
            get { return _SelectedStep; }
            set { _SelectedStep = value; OnPropertyChanged(nameof(SelectedStep)); }
        }

        private string _CurrentFilePath;
        public string CurrentFilePath
        {
            get { return _CurrentFilePath; }
            set { _CurrentFilePath = value; OnPropertyChanged(nameof(CurrentFilePath)); }
        }

        private bool _IsDirty;
        public bool IsDirty
        {
            get { return _IsDirty; }
            set { _IsDirty = value; OnPropertyChanged(nameof(IsDirty)); }
        }

        private string _StatusMessage;
        public string StatusMessage
        {
            get { return _StatusMessage; }
            set { _StatusMessage = value; OnPropertyChanged(nameof(StatusMessage)); }
        }

        public ObservableCollection<string> StepTypeOptions { get; private set; }

        private string _SelectedStepTypeOption;
        public string SelectedStepTypeOption
        {
            get { return _SelectedStepTypeOption; }
            set { _SelectedStepTypeOption = value; OnPropertyChanged(nameof(SelectedStepTypeOption)); }
        }

        private string _XamlText;
        public string XamlText
        {
            get => _XamlText;
            set
            {
                if (SetProperty(ref _XamlText, value))
                {
                    IsDirty = true;
                    // 可選：做 debounce validate（之後再加）
                }
            }
        }

        private bool _IsValid;
        public bool IsValid
        {
            get => _IsValid;
            set => SetProperty(ref _IsValid, value);
        }

        private string _ErrorText;
        public string ErrorText
        {
            get => _ErrorText;
            set => SetProperty(ref _ErrorText, value);
        }

        #endregion

        public void SaveToXaml(RecipeDefinition recipe, string path)
        {
            var schema = new System.Xaml.XamlSchemaContext();
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var writer = new System.Xaml.XamlXmlWriter(fs, schema))
            {
                System.Xaml.XamlServices.Save(writer, recipe);
            }
        }

        private void Load()
        {
            var ofd = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Recipe XAML (*.xaml)|*.xaml|All Files (*.*)|*.*",
                InitialDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "Recipes")
            };

            if (ofd.ShowDialog() == true)
            {
                var recipe = _RecipeFactory.LoadFromXaml(ofd.FileName);

                // replace model and steps
                CurrentRecipe = recipe;
                Steps = new ObservableCollection<RecipeStep>(recipe.Steps);
                SelectedStep = Steps.FirstOrDefault();
                CurrentFilePath = ofd.FileName;

                HookDirtyTracking();
                IsDirty = false;
                StatusMessage = "Loaded: " + Path.GetFileName(ofd.FileName);
            }
        }

        private bool CanSave()
        {
            // Save if we have a path or dirty
            return !string.IsNullOrWhiteSpace(CurrentFilePath) && IsDirty;
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(CurrentFilePath))
            {
                SaveAs();
                return;
            }

            SyncStepsToRecipe();
            SaveToXaml(CurrentRecipe, CurrentFilePath);
            IsDirty = false;
            StatusMessage = $"Saved: {Path.GetFileName(CurrentFilePath)}";
        }

        private void SaveAs()
        {
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Recipe XAML (*.xaml)|*.xaml|All Files (*.*)|*.*",
                InitialDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Files", "Recipes"),
                FileName = string.IsNullOrWhiteSpace(CurrentRecipe?.Name) ? "Recipe" : CurrentRecipe.Name
            };

            if (sfd.ShowDialog() == true)
            {
                CurrentFilePath = sfd.FileName;
                Save();
            }
        }

        private void AddStep()
        {
            var step = CreateStepByName(SelectedStepTypeOption);
            if (step == null) return;

            Steps.Add(step);
            SelectedStep = step;
            IsDirty = true;
        }

        private void RemoveSelected()
        {
            if (SelectedStep == null) return;

            int idx = Steps.IndexOf(SelectedStep);
            Steps.Remove(SelectedStep);
            SelectedStep = (idx >= 0 && idx < Steps.Count) ? Steps[idx] : Steps.LastOrDefault();
            IsDirty = true;
        }

        private bool CanMove(int delta)
        {
            if (SelectedStep == null) return false;
            int idx = Steps.IndexOf(SelectedStep);
            int newIdx = idx + delta;
            return idx >= 0 && newIdx >= 0 && newIdx < Steps.Count;
        }

        private void MoveSelected(int delta)
        {
            if (!CanMove(delta)) return;

            int idx = Steps.IndexOf(SelectedStep);
            int newIdx = idx + delta;

            Steps.Move(idx, newIdx);
            IsDirty = true;
        }

        private RecipeStep CreateStepByName(string name)
        {
            switch (name)
            {
                case "FlowStep":
                    return new FlowStep(); // Command/WaitTimeMs 由 UI 編輯
                case "DelayStep":
                    return new DelayStep();
                case "MoveAxesStep":
                    return new MoveAxesStep();
                case "MotionStep":
                    return new MotionStep();
                case "LaserStep":
                    return new LaserStep(); // ActionText/Mode/Value... 由 UI 編輯
                case "MovePathStep":
                    return new MovePathStep();
                default:
                    return null;
            }
        }

        private void SyncStepsToRecipe()
        {
            if (CurrentRecipe == null) return;

            CurrentRecipe.Steps.Clear();
            foreach (var s in Steps)
                CurrentRecipe.Steps.Add(s);
        }

        /// <summary>
        /// Dirty tracking：當 Steps 集合或 SelectedStep 屬性變更時，標記 Dirty。
        /// 進階：你也可以對每個 Step 類別實作 INotifyPropertyChanged，這裡就可更精準追蹤欄位變動。
        /// </summary>
        private void HookDirtyTracking()
        {
            UnhookDirtyTracking();
            if (Steps == null) return;

            _stepsCollectionChangedHandler = (s, e) => { IsDirty = true; };
            Steps.CollectionChanged += _stepsCollectionChangedHandler;

            foreach (var step in Steps)
            {
                if (step is INotifyPropertyChanged npc)
                {
                    PropertyChangedEventHandler handler = (s, e) => { IsDirty = true; };
                    npc.PropertyChanged += handler;
                    _stepHandlers[npc] = handler;
                }
            }
        }

        private NotifyCollectionChangedEventHandler _stepsCollectionChangedHandler;
        private readonly Dictionary<INotifyPropertyChanged, PropertyChangedEventHandler> _stepHandlers = new Dictionary<INotifyPropertyChanged, PropertyChangedEventHandler>();

        private void UnhookDirtyTracking()
        {
            if (Steps != null && _stepsCollectionChangedHandler != null)
                Steps.CollectionChanged -= _stepsCollectionChangedHandler;

            foreach (var kvp in _stepHandlers)
                kvp.Key.PropertyChanged -= kvp.Value;

            _stepHandlers.Clear();
        }

        private readonly RecipeRuntimeContext _DesignTimeCtx = new RecipeRuntimeContext
        {
            // 這裡可放一些預設/假 service，或保持 null 只做基本檢查
            DefaultTimeoutSec = 10
        };

        private RecipeDefinition _ParsedRecipeCache;

        private void ValidateXaml()
        {
            _ParsedRecipeCache = null;
            ErrorText = "";

            if (!_RecipeFactory.TryLoadFromXamlText(XamlText, out var recipe, out var parseErr, out var line, out var pos))
            {
                IsValid = false;
                ErrorText = (line > 0)
                    ? $"XAML Parse Error @ ({line},{pos}): {parseErr}"
                    : $"XAML Parse Error: {parseErr}";
                StatusMessage = "Parse failed";
                return;
            }

            // Semantic Validate
            var errors = _RecipeFactory.Validate(recipe, _DesignTimeCtx);
            if (errors != null && errors.Count > 0)
            {
                IsValid = false;
                ErrorText = string.Join(Environment.NewLine, errors);
                StatusMessage = "Validation failed";
                return;
            }

            IsValid = true;
            ErrorText = "OK";
            _ParsedRecipeCache = recipe;
            StatusMessage = "Validation OK";
        }

        private void ApplyXaml()
        {
            // 確保最新 XamlText 已驗證
            ValidateXaml();
            if (!IsValid || _ParsedRecipeCache == null) return;

            CurrentRecipe = _ParsedRecipeCache;
            Steps = new ObservableCollection<RecipeStep>(CurrentRecipe.Steps);
            SelectedStep = Steps.FirstOrDefault();

            HookDirtyTracking(); // 建議做成「可解除訂閱」版本，避免累積
            IsDirty = false;
            StatusMessage = "Applied XAML to model";
        }

        #region Commands

        public RelayCommand SaveCommand { get; private set; }
        public RelayCommand SaveAsCommand { get; private set; }
        public RelayCommand LoadCommand { get; private set; }
        public RelayCommand AddStepCommand { get; private set; }
        public RelayCommand RemoveStepCommand { get; private set; }
        public RelayCommand MoveUpCommand { get; private set; }
        public RelayCommand MoveDownCommand { get; private set; }
        public RelayCommand ValidateCommand { get; private set; }
        public RelayCommand ApplyCommand { get; private set; }

        #endregion
    }
}
