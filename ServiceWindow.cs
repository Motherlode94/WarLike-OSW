using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using WarLikeOSW.Core;
namespace WarLikeOSW;
internal sealed class ServiceWindow : Window
{
    private readonly ListBox list=new(){DisplayMemberPath="Name"};
    private readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    public ServiceWindow(IEnumerable<Entry> entries)
    {
        Title="Applications WarLike"; Width=650; Height=480;
        var all=entries.Where(e=>ServiceCatalog.IsWebUrl(e.Target)).ToList();
        var root=new DockPanel{Margin=new Thickness(12)};
        var search=new TextBox{Margin=new Thickness(0,0,0,8),ToolTip="Rechercher un service"};
        DockPanel.SetDock(search,Dock.Top);root.Children.Add(search);
        var bar=new WrapPanel();DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
        void Add(string label,Action action){var b=new Button{Content=label,Padding=new Thickness(8),Margin=new Thickness(3)};b.Click+=(_,_)=>action();bar.Children.Add(b);}
        Add("Ouvrir",()=>Run(false));Add("Copier le lien",()=>Run(true));
        DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);root.Children.Add(list);Content=root;
        list.ItemsSource=all; search.TextChanged+=(_,_)=>list.ItemsSource=EntrySearch.Filter(all,search.Text,_=>false).Select(view=>all.First(entry=>entry.Target==view.Target)).ToList();
        list.MouseDoubleClick+=(_,e)=>{if(e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(list,source) is ListBoxItem)Run(false);};
        list.KeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter){Run(false);e.Handled=true;}};
        search.KeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Down && list.Items.Count>0){list.SelectedIndex=0;list.Focus();e.Handled=true;}};
        Loaded+=(_,_)=>search.Focus(); list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is Entry e)status.Text=e.Description+" · "+e.Target;};
    }
    private void Run(bool copy)
    {
        if(list.SelectedItem is not Entry entry || !ServiceCatalog.IsWebUrl(entry.Target))return;
        try{if(copy)Clipboard.SetText(entry.Target);else Process.Start(new ProcessStartInfo(entry.Target){UseShellExecute=true});}
        catch(Exception e){status.Text=e.Message;}
    }
}
