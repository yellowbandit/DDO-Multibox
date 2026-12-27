using System.Windows.Controls;
using DdoLauncher.ViewModels;

namespace DdoLauncher.Views;

public partial class PreferencesView : UserControl
{
    public PreferencesView()
    {
        InitializeComponent();
        if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
            return;
        var main = Application.Current.MainWindow?.DataContext as MainViewModel;
        if (main != null)
            DataContext = new PreferencesViewModel(main);
    }
}
