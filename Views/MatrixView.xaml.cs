using System.Windows.Controls;
using DdoLauncher.ViewModels;

namespace DdoLauncher.Views;

public partial class MatrixView : UserControl
{
    public MatrixView()
    {
        InitializeComponent();
        if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
            return;
        var main = Application.Current.MainWindow?.DataContext as MainViewModel;
        if (main != null)
            DataContext = new MatrixViewModel(main);
    }
}
