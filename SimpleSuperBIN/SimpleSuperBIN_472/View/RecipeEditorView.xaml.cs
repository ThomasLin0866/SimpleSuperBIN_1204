using CommunityToolkit.Mvvm.Messaging;
using SimpleSuperbIN_472.ViewModel;
using System.Windows;

namespace SimpleSuperbIN_472.View
{
    /// <summary>
    /// RecipeEditorView.xaml 的互動邏輯
    /// </summary>
    public partial class RecipeEditorView : Window
    {
        public RecipeEditorView() : this(WeakReferenceMessenger.Default) { }

        public RecipeEditorView(IMessenger messenger)
        {
            InitializeComponent();
            DataContext = new RecipeEditorViewModel(messenger, null);
        }

        public RecipeEditorView(RecipeEditorViewModel recipeEditorViewModel)
        {
            InitializeComponent();
            if (null == recipeEditorViewModel)
                DataContext = new RecipeEditorViewModel(WeakReferenceMessenger.Default, null);
            else
                DataContext = recipeEditorViewModel;
        }

        protected override void OnClosed(System.EventArgs e)
        {
            (DataContext as RecipeEditorViewModel)?.Dispose();
            base.OnClosed(e);
        }
    }
}
