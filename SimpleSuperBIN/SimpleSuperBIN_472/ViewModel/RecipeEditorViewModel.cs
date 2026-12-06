using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperbIN_472.Recipes;
using SimpleSuperbIN_472.Recipes.Steps;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Data;
using Win_SuperBBase_DLL.Helpers;
using Win_SuperBBase_DLL.ViewModel;
using SimpleSuperbIN_472.FlowControl;
using Win_ACSController_472.Model;
using Win_LaserControl_DLL.Model;

namespace SimpleSuperbIN_472.ViewModel
{
    public class StepTypeNameConverter : IValueConverter
    {
        private static readonly Dictionary<Type, string> TypeToName = new Dictionary<Type, string>
        {
            { typeof(FlowStep), "FlowStep" },
            { typeof(DelayStep), "DelayStep" },
            { typeof(MoveAxesStep), "MoveAxesStep" },
            { typeof(MotionStep), "MotionStep" },
            { typeof(LaserStep), "LaserStep" },
            { typeof(MovePathStep), "MovePathStep" },
            { typeof(BeamViewStep), "BeamViewStep" },
            { typeof(EnergyMaxStep), "EnergyMaxStep" },
        };

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value != null && TypeToName.TryGetValue(value.GetType(), out var name))
                return name;
            return "Unknown";
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return null;
        }
    }

    /// <summary>
    /// MultiBinding Converter：取得 Step 在 Steps 集合中的 1-based 序號。
    ///
    /// MultiBinding 用法：
    ///   values[0] = 目前 Step 物件  (Binding .)
    ///   values[1] = Steps 集合      (Binding DataContext.Steps, RelativeSource Window)
    ///
    /// 輸出：字串 "#1", "#2" ...
    ///       若找不到則回傳 "#?"
    /// </summary>
    public class StepIndexConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType,
                              object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
                return "#?";

            var step = values[0];
            var steps = values[1] as IList<RecipeStep>;

            if (step == null || steps == null)
                return "#?";

            int idx = steps.IndexOf(step as RecipeStep);
            return idx >= 0 ? $"#{idx + 1}" : "#?";
        }

        public object[] ConvertBack(object value, Type[] targetTypes,
                                    object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    public class RecipeEditorViewModel : NotifyObjectBase, IDisposable
    {
        public override string ModelName { get; set; } = "RecipeEditorViewModel";
        private readonly IMessenger _Messenger;
        private readonly RecipeFactory _RecipeFactory;

        public RecipeEditorViewModel(IMessenger messenger, RecipeRuntimeContext recipeRuntimeContext)
        {
            _Messenger = messenger;
            _RecipeFactory = new RecipeFactory();
            _DesignTimeCtx = recipeRuntimeContext;

            CurrentRecipe = new RecipeDefinition { Name = "NewRecipe", Version = "1.0" };
            Steps = new ObservableCollection<RecipeStep>(CurrentRecipe.Steps);

            InitializeOptionSources();
            InitializeCommands();

            HookDirtyTracking();
            StatusMessage = "Ready";
        }

        #region InitializeCommands

        private void InitializeCommands()
        {
            LoadCommand = new RelayCommand(_ => Load(), _ => true);
            SaveCommand = new RelayCommand(_ => Save(), _ => CanSave());
            SaveAsCommand = new RelayCommand(_ => SaveAs(), _ => true);
            NewCommand = new RelayCommand(_ => NewRecipe(), _ => true);

            AddStepCommand = new RelayCommand(_ => AddStep(), _ => true);
            RemoveStepCommand = new RelayCommand(_ => RemoveSelected(), _ => SelectedStep != null);

            DuplicateCommand = new RelayCommand(_ => DuplicateSelected(), _ => SelectedStep != null);

            MoveUpCommand = new RelayCommand(_ => MoveSelected(-1), _ => CanMove(-1));
            MoveDownCommand = new RelayCommand(_ => MoveSelected(+1), _ => CanMove(+1));

            ValidateCommand = new RelayCommand(_ => ValidateXaml(), _ => true);
            ApplyCommand = new RelayCommand(_ => ApplyXaml(), _ => IsValid);
        }

        #endregion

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
            get => _Steps;
            set 
            { 
                SetProperty(ref _Steps, value);
                OnPropertyChanged(nameof(Steps)); 
            }
        }

        private RecipeStep _SelectedStep;
        public RecipeStep SelectedStep
        {
            get => _SelectedStep;
            set 
            { 
                SetProperty(ref _SelectedStep, value);
                OnPropertyChanged(nameof(SelectedStep));
                OnPropertyChanged(nameof(SelectedStepIndex));
            }
        }

        public int SelectedStepIndex =>
            (SelectedStep != null && Steps != null)
            ? Steps.IndexOf(SelectedStep) + 1
            : 0;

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

        #region Options

        public ObservableCollection<string> StepTypeOptions { get; private set; }

        public ObservableCollection<FlowControlTaskCommand> FlowCommandOptions { get; private set; }

        public ObservableCollection<string> MotionCommandOptions { get; private set; }

        public ObservableCollection<string> MotionAxisOptions { get; private set; }

        public ObservableCollection<string> LaserActionOptions { get; private set; }

        public ObservableCollection<string> LaserModeOptions { get; private set; }

        public ObservableCollection<string> LaserValueStrOptions { get; private set; }

        private void InitializeOptionSources()
        {
            StepTypeOptions = new ObservableCollection<string>(new[]
            {
                "FlowStep",
                "DelayStep",
                "MoveAxesStep",
                "MotionStep",
                "LaserStep",
                "MovePathStep",
                "BeamViewStep",
                "EnergyMaxStep",
                "RunBufferStep",
                "DIOStep",
            });
            SelectedStepTypeOption = StepTypeOptions.FirstOrDefault();

            FlowCommandOptions = new ObservableCollection<FlowControlTaskCommand>(new[]
            {
                FlowControlTaskCommand.Start,
                FlowControlTaskCommand.Stop,
                FlowControlTaskCommand.Reset,
                FlowControlTaskCommand.Delay
            });

            MotionCommandOptions = new ObservableCollection<string>(new[]
            {
                MotionTaskCommand.MoveTo_Position_Axes.ToString(),
                MotionTaskCommand.MoveTo_Position.ToString(),
                MotionTaskCommand.Set_Velocity.ToString(),
                MotionTaskCommand.Wait_Until_Stop.ToString(),
                MotionTaskCommand.Wait_Until_Position.ToString(),
                MotionTaskCommand.Wait_Until_Settled.ToString(),
                MotionTaskCommand.Halt.ToString(),
                MotionTaskCommand.Run_Buffer.ToString(),
                MotionTaskCommand.Set_PEG.ToString()
            });

            MotionAxisOptions = new ObservableCollection<string>(new[]
            {
                "",
                "X",
                "Y",
                "Z",
                "R",
                "T1",
                "T2"
            });

            LaserActionOptions = new ObservableCollection<string>(new[]
            {
                LaserTaskCommand.Run.ToString(),
                LaserTaskCommand.Stop.ToString(),
                LaserTaskCommand.Fire.ToString(),
                LaserTaskCommand.Energy.ToString(),
                LaserTaskCommand.Burst.ToString(),
                LaserTaskCommand.Attenuator.ToString(),
                LaserTaskCommand.PGConfig.ToString(),
                LaserTaskCommand.Wait.ToString()
            });

            LaserModeOptions = new ObservableCollection<string>(new[]
            {
                "",
                "RunStop",
                "SetEnergyLevel",
                "SetBurstLength",
                "SetBurstMode",
                "SetAttnValue355nm",
                "SetAttnValue532nm",
                "SetAttnValue1064nm",
                "355nm",
                "532nm",
                "1064nm",
                "Wait"
            });

            LaserValueStrOptions = new ObservableCollection<string>(new[]
            {
                "",
                "Run",
                "Stop",
                "OFF",
                "Adjustment",
                "Maximum",
                "Continuous",
                "Burst",
                "Trigger",
                "355nm",
                "532nm",
                "1064nm"
            });
        }

        #endregion

        #region File Operations

        public void SaveToXaml(RecipeDefinition recipe, string path)
        {
            var schema = new System.Xaml.XamlSchemaContext();
            using (var ms = new MemoryStream())
            {
                using (var writer = new System.Xaml.XamlXmlWriter(ms, schema,
                    new System.Xaml.XamlXmlWriterSettings { CloseOutput = false }))
                {
                    System.Xaml.XamlServices.Save(writer, recipe);
                }

                // 重新格式化（XamlServices 輸出的是單行）
                ms.Position = 0;
                var rawXml = new StreamReader(ms).ReadToEnd();
                var formatted = PrettyXml(rawXml);

                File.WriteAllText(path, formatted, System.Text.Encoding.UTF8);
            }
        }

        private static string PrettyXml(string xml)
        {
            try
            {
                var doc = System.Xml.Linq.XDocument.Parse(xml);
                return doc.ToString();
            }
            catch
            {
                return xml; // 無法格式化就原樣回傳
            }
        }

        private void NewRecipe()
        {
            if (IsDirty)
            {
                var r = System.Windows.MessageBox.Show(
                    "目前有未儲存的變更，確定要新建嗎？",
                    "New Recipe", System.Windows.MessageBoxButton.YesNo);
                if (r != System.Windows.MessageBoxResult.Yes) return;
            }

            CurrentRecipe = new RecipeDefinition { Name = "NewRecipe", Version = "1.0" };
            Steps = new ObservableCollection<RecipeStep>(CurrentRecipe.Steps);
            SelectedStep = null;
            CurrentFilePath = "";
            XamlText = "";
            IsValid = false;
            ErrorText = "";
            IsDirty = false;
            HookDirtyTracking();
            StatusMessage = "New recipe created";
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
                try
                {
                    var recipe = _RecipeFactory.LoadFromXaml(ofd.FileName);

                    CurrentRecipe = recipe;
                    Steps = new ObservableCollection<RecipeStep>(recipe.Steps);
                    SelectedStep = Steps.FirstOrDefault();
                    CurrentFilePath = ofd.FileName;
                    XamlText = File.ReadAllText(ofd.FileName); // 讓 XAML 面板同步
                    IsValid = true;
                    ErrorText = "OK";

                    HookDirtyTracking();
                    IsDirty = false;
                    StatusMessage = "Loaded: " + Path.GetFileName(ofd.FileName);
                    Model.RecipeTrace.Write("LOAD_XAML", $"File={ofd.FileName}");
                }
                catch (Exception ex)
                {
                    IsValid = false;
                    ErrorText = ex.Message;
                    StatusMessage = "Load failed";
                }
            }
        }

        private bool CanSave()
        {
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
            XamlText = File.ReadAllText(CurrentFilePath);
            IsDirty = false;
            StatusMessage = $"Saved: {Path.GetFileName(CurrentFilePath)}";
            Model.RecipeTrace.Write("SAVE_XAML", $"File={CurrentFilePath}");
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

        #endregion

        #region Step CRUD

        private void AddStep()
        {
            var step = CreateStepByName(SelectedStepTypeOption);
            if (step == null) return;

            int idx = SelectedStep != null ? Steps.IndexOf(SelectedStep) + 1 : Steps.Count;
            Steps.Insert(idx, step);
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

        private void DuplicateSelected()
        {
            if (SelectedStep == null) return;

            RecipeStep clone = CloneStep(SelectedStep);
            if (clone == null) return;

            int idx = Steps.IndexOf(SelectedStep) + 1;
            Steps.Insert(idx, clone);
            SelectedStep = clone;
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
                    return new FlowStep
                    {
                        Command = FlowControlTaskCommand.Delay,
                        WaitTimeMs = 100
                    };
                case "DelayStep":
                    return new DelayStep
                    {
                        Milliseconds = 1000
                    };
                case "MoveAxesStep":
                    return new MoveAxesStep
                    {
                        X = 0,
                        Y = 0,
                        WaitUntilStop = true,
                        PreMoveDelayMs = 0,
                        MoveDelayMs = 0,
                        ExtraDelayMs = 0
                    };
                case "MotionStep":
                    return new MotionStep
                    {
                        CommandText = MotionTaskCommand.MoveTo_Position_Axes.ToString(),
                        Axis = "X",
                        DependencyAxis = "Y",
                        WaitUntilStop = true,
                        PreMoveDelayMs = 0,
                        MoveDelayMs = 0,
                        ExtraDelayMs = 0,
                        Description = "",
                        FailOnUnknown = false
                    };
                case "LaserStep":
                    return new LaserStep
                    {
                        ActionText = LaserTaskCommand.Energy.ToString(),
                        Mode = "SetEnergyLevel",
                        ValueStr = "Maximum",
                        Value = 0,
                        WaitTimeMs = 100,
                        Description = "",
                        FailOnUnknown = false
                    };
                case "MovePathStep":
                    return new MovePathStep();
                case "BeamViewStep":
                    return new BeamViewStep();
                case "EnergyMaxStep":
                    return new EnergyMaxStep();
                case "RunBufferStep":
                    return new RunBufferStep();
                case "DIOStep":
                    return new DIOStep();
                default:
                    return null;
            }
        }

        /// <summary>透過 XAML 序列化做 deep-clone</summary>
        private static RecipeStep CloneStep(RecipeStep step)
        {
            try
            {
                string xml = System.Xaml.XamlServices.Save(step);
                return System.Xaml.XamlServices.Load(
                    new System.IO.StringReader(xml)) as RecipeStep;
            }
            catch
            {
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

        #endregion

        #region Dirty Tracking

        /// <summary>
        /// Dirty tracking：當 Steps 集合或 SelectedStep 屬性變更時，標記 Dirty。
        /// 進階：你也可以對每個 Step 類別實作 INotifyPropertyChanged，這裡就可更精準追蹤欄位變動。
        /// </summary>
        private void HookDirtyTracking()
        {
            UnhookDirtyTracking();
            if (Steps == null) return;

            _stepsCollectionChangedHandler = (s, e) => 
            { 
                IsDirty = true;
                if (e.NewItems != null)
                    foreach (var item in e.NewItems)
                        HookStep(item as RecipeStep);
                if (e.OldItems != null)
                    foreach (var item in e.OldItems)
                        UnhookStep(item as RecipeStep);
            };
            Steps.CollectionChanged += _stepsCollectionChangedHandler;

            foreach (var step in Steps)
                HookStep(step);
        }

        private void HookStep(RecipeStep step)
        {
            if (step is INotifyPropertyChanged npc && !_stepHandlers.ContainsKey(npc))
            {
                PropertyChangedEventHandler h = (s, e) => { IsDirty = true; };
                npc.PropertyChanged += h;
                _stepHandlers[npc] = h;
            }
        }

        private void UnhookStep(RecipeStep step)
        {
            if (step is INotifyPropertyChanged npc && _stepHandlers.TryGetValue(npc, out var h))
            {
                npc.PropertyChanged -= h;
                _stepHandlers.Remove(npc);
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

        #endregion

        #region XAML Validate / Apply

        private readonly RecipeRuntimeContext _DesignTimeCtx = new RecipeRuntimeContext
        {
            // 這裡可放一些預設/假 service，或保持 null 只做基本檢查
            DefaultTimeoutMs = 10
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

        #endregion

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
        public RelayCommand DuplicateCommand { get; private set; }
        public RelayCommand NewCommand { get; private set; }

        #endregion

        #region IDisposable

        public new void Dispose()
        {
            UnhookDirtyTracking();
        }

        #endregion
    }
}
