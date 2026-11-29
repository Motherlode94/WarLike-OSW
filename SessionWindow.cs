using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using WarLikeOSW.Core;
namespace WarLikeOSW;
internal sealed class SessionWindow : Window
{
    private sealed record Profile(string Name,List<string> Targets);
    private static readonly string Store=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"WarLikeOSW","sessions.json");
    private readonly List<Profile> profiles=new();
    private readonly ListBox saved=new(){DisplayMemberPath="Name"};
    private readonly ListBox choices=new(){DisplayMemberPath="Name",SelectionMode=SelectionMode.Extended};
    private readonly TextBox name=new(){Margin=new Thickness(0,4,0,4)};
    private readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    private readonly List<Entry> catalog;
    private readonly Action<string> launch;
    public SessionWindow(IEnumerable<Entry> entries,Action<string> open)
    {
        Title="Espaces de travail";Width=720;Height=540;launch=open;
        catalog=entries.GroupBy(e=>e.Target,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToList();
        try{profiles.AddRange((JsonSerializer.Deserialize<List<Profile>>(File.ReadAllText(Store))??new()).Where(p=>p!=null&&!string.IsNullOrWhiteSpace(p.Name)&&p.Targets!=null).Take(100));}catch{}
        var root=new DockPanel{Margin=new Thickness(12)};
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        top.Children.Add(new TextBlock{Text="Nom du workspace"});top.Children.Add(name);
        var bar=new WrapPanel();top.Children.Add(bar);
        void Add(string label,Action action){var b=new Button{Content=label,Margin=new Thickness(3),Padding=new Thickness(8)};b.Click+=(_,_)=>action();bar.Children.Add(b);}
        Add("Enregistrer",SaveSelection);Add("Restaurer",Restore);Add("Supprimer le profil",()=>{if(saved.SelectedItem is Profile p&&MessageBox.Show(this,"Supprimer ce profil local ?",Title,MessageBoxButton.YesNo)==MessageBoxResult.Yes){profiles.Remove(p);Persist();}});
        DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);
        var columns=new Grid();columns.ColumnDefinitions.Add(new ColumnDefinition());columns.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetColumn(choices,1);columns.Children.Add(saved);columns.Children.Add(choices);root.Children.Add(columns);Content=root;
        choices.ItemsSource=catalog;Refresh();
        saved.SelectionChanged+=(_,_)=>{if(saved.SelectedItem is not Profile p)return;name.Text=p.Name;choices.UnselectAll();foreach(var e in catalog.Where(e=>p.Targets.Contains(e.Target)))choices.SelectedItems.Add(e);};
    }
    private void Refresh(){saved.ItemsSource=null;saved.ItemsSource=profiles.ToList();}
    private void SaveSelection()
    {
        string key=name.Text.Trim();var targets=choices.SelectedItems.OfType<Entry>().Select(e=>e.Target).Take(30).ToList();
        if(key.Length==0||key.Length>80||targets.Count==0){status.Text="Nom (1–80 caractères) et applications requis.";return;}
        var old=profiles.FirstOrDefault(p=>string.Equals(p.Name,key,StringComparison.OrdinalIgnoreCase));
        if(old!=null&&MessageBox.Show(this,"Remplacer ce profil ?",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        if(old!=null)profiles.Remove(old);else if(profiles.Count>=100){status.Text="Limite de profils atteinte.";return;}
        profiles.Add(new(key,targets));Persist();
    }
    private void Persist(){try{Directory.CreateDirectory(Path.GetDirectoryName(Store)!);string tmp=Store+"."+Guid.NewGuid().ToString("N")+".tmp";try{File.WriteAllText(tmp,JsonSerializer.Serialize(profiles));File.Move(tmp,Store,true);}finally{if(File.Exists(tmp))File.Delete(tmp);}status.Text="Profils enregistrés.";}catch(Exception e){status.Text=e.Message;}Refresh();}
    private void Restore()
    {
        if(saved.SelectedItem is not Profile p)return;
        var targets=p.Targets.Where(t=>catalog.Any(e=>e.Target==t)).Distinct().Take(30).ToList();
        if(targets.Count==0){status.Text="Aucun raccourci disponible.";return;}
        if(MessageBox.Show(this,$"Ouvrir {targets.Count} applications ou services ?",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        foreach(var target in targets)launch(target);
        status.Text="Demandes de lancement envoyées.";
    }
}
