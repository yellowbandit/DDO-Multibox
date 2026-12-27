using System.Windows.Controls;
using DdoLauncher.ViewModels;

namespace DdoLauncher.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is DashboardViewModel) return;
            var main = Application.Current.MainWindow?.DataContext as MainViewModel;
            if (main != null)
                DataContext = new DashboardViewModel(main);
        };
    }
}
