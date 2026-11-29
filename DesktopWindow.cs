using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using WarLikeOSW.Core;
namespace WarLikeOSW;
internal sealed class DesktopWindow : Window
{
    private static readonly string Store=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"WarLikeOSW","desktop.json");
    private readonly List<Entry> catalog;
    private readonly ListBox available=new(){DisplayMemberPath="Name"};
    private readonly ListBox pinned=new(){DisplayMemberPath="Name"};
    private readonly WrapPanel tiles=new();
    private readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    private readonly Action<string> launch;
    private List<string> ids=new();
    public DesktopWindow(IEnumerable<Entry> entries,Action<string> open)
    {
        Title="Bureau WarLike";Width=850;Height=560;MinWidth=480;MinHeight=350;
        catalog=entries.GroupBy(e=>e.Target,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToList();launch=open;
        try{ids=(JsonSerializer.Deserialize<List<string>>(File.ReadAllText(Store))??new()).Where(id=>catalog.Any(e=>e.Target==id)).Distinct().ToList();}catch{}
        var root=new DockPanel{Margin=new Thickness(16)};
        var tools=new WrapPanel();DockPanel.SetDock(tools,Dock.Top);root.Children.Add(tools);
        void Add(string label,Action action){var b=new Button{Content=label,Padding=new Thickness(8),Margin=new Thickness(3)};b.Click+=(_,_)=>action();tools.Children.Add(b);}
        Add("Épingler",()=>{if(available.SelectedItem is Entry e&&!ids.Contains(e.Target)){ids.Add(e.Target);Save();}});
        Add("Retirer",()=>{if(pinned.SelectedItem is Entry e){ids.Remove(e.Target);Save();}});
        Add("Monter",()=>Move(-1));Add("Descendre",()=>Move(1));
        DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);
        var columns=new Grid();columns.ColumnDefinitions.Add(new ColumnDefinition());columns.ColumnDefinitions.Add(new ColumnDefinition());columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});
        void Column(int index,string title,UIElement content){var d=new DockPanel{Margin=new Thickness(4)};var h=new TextBlock{Text=title,FontWeight=FontWeights.Bold,Margin=new Thickness(0,0,0,8)};DockPanel.SetDock(h,Dock.Top);d.Children.Add(h);d.Children.Add(content);Grid.SetColumn(d,index);columns.Children.Add(d);}
        Column(0,"Applications",available);Column(1,"Épinglées",pinned);Column(2,"Bureau / raccourcis",new ScrollViewer{Content=tiles});root.Children.Add(columns);Content=root;
        available.ItemsSource=catalog;Refresh();
    }
    private void Move(int delta){if(pinned.SelectedItem is not Entry e)return;int i=ids.IndexOf(e.Target),j=i+delta;if(i<0||j<0||j>=ids.Count)return;(ids[i],ids[j])=(ids[j],ids[i]);Save();pinned.SelectedItem=catalog.First(x=>x.Target==e.Target);}
    private void Refresh(){var entries=ids.Select(id=>catalog.First(e=>e.Target==id)).ToList();pinned.ItemsSource=entries;tiles.Children.Clear();foreach(var e in entries){var b=new Button{Content=e.Name,Width=140,Height=65,Margin=new Thickness(4),ToolTip=e.Description};b.Click+=(_,_)=>launch(e.Target);tiles.Children.Add(b);}}
    private void Save(){try{Directory.CreateDirectory(Path.GetDirectoryName(Store)!);var tmp=Store+"."+Guid.NewGuid().ToString("N")+".tmp";try{File.WriteAllText(tmp,JsonSerializer.Serialize(ids));File.Move(tmp,Store,true);}finally{if(File.Exists(tmp))File.Delete(tmp);}status.Text="Bureau enregistré.";}catch(Exception e){status.Text=e.Message;}Refresh();}
}
