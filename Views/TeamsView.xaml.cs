using System.Windows.Controls;
using System.Windows.Input;
using DdoLauncher.ViewModels;

namespace DdoLauncher.Views;

public partial class TeamsView : UserControl
{
    public TeamsView()
    {
        InitializeComponent();
        if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
            return;
        var main = Application.Current.MainWindow?.DataContext as MainViewModel;
        if (main != null)
            DataContext = new TeamsViewModel(main);
    }

    private void TeamCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.DataContext is TeamCardViewModel team)
        {
            if (DataContext is TeamsViewModel vm)
            {
                foreach (var t in vm.Teams)
                    t.IsSelected = t == team;
                vm.SelectedTeam = team;
            }
        }
    }
}
