using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
namespace WarLikeOSW;
internal sealed class FileWindow : Window
{
    private record Item(string Path,bool Directory) { public override string ToString()=> (Directory?"[Dossier] ":"")+System.IO.Path.GetFileName(Path); }
    private readonly ListBox list=new();
    private readonly TextBox address=new();
    private readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    private string current="";
    private int generation;
    private readonly Stack<string> history = new();
    private bool navigatingBack;
    public FileWindow()
    {
        Title="Explorateur de fichiers"; Width=750; Height=500;
        var root=new DockPanel{Margin=new Thickness(12)};
        var tools=new WrapPanel(); DockPanel.SetDock(tools,Dock.Top); root.Children.Add(tools);
        void Add(string label,Action action){var b=new Button{Content=label,Margin=new Thickness(3),Padding=new Thickness(8)};b.Click+=(_,_)=>action();tools.Children.Add(b);}
        Add("Documents",()=>Navigate(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)));
        Add("Bureau",()=>Navigate(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)));
        Add("Retour",()=>{if(history.Count>0){navigatingBack=true;Navigate(history.Peek());}});
        Add("Parent",()=>{if(current.Length>0 && Directory.GetParent(current) is {} parent)Navigate(parent.FullName);});
        Add("Aller",()=>Navigate(address.Text)); Add("Actualiser",()=>Navigate(current)); Add("Afficher dans Explorer",Open); Add("Copier le chemin",()=>{if(list.SelectedItem is Item item){try{Clipboard.SetText(item.Path);status.Text="Chemin copié.";}catch(Exception e){status.Text=e.Message;}}});
        DockPanel.SetDock(address,Dock.Top);root.Children.Add(address);DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);root.Children.Add(list);Content=root;
        list.MouseDoubleClick+=(_,_)=>Open();
        address.KeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter)Navigate(address.Text);};
        Loaded+=(_,_)=>Navigate(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        Closed+=(_,_)=>generation++;
    }
    private async void Navigate(string path)
    {
        int request=++generation;
        bool back=navigatingBack; navigatingBack=false;
        try{
            if(!System.IO.Path.IsPathFullyQualified(path))throw new IOException("Chemin absolu requis.");
            path=System.IO.Path.GetFullPath(path);
            var items=await Task.Run(()=>Directory.EnumerateFileSystemEntries(path).Take(5001).Select(p=>new Item(p,Directory.Exists(p))).OrderByDescending(i=>i.Directory).ThenBy(i=>i.Path,StringComparer.CurrentCultureIgnoreCase).ToList());
            if(request!=generation)return;
            if(back){if(history.Count>0 && history.Peek()==path)history.Pop();}
            else if(current.Length>0 && !string.Equals(current,path,StringComparison.OrdinalIgnoreCase))history.Push(current);
            current=path;address.Text=path;list.ItemsSource=items.Take(5000).ToList();status.Text=items.Count>5000?"Affichage limité à 5 000 éléments.":$"{items.Count} éléments";
        }catch(Exception e){if(request==generation)status.Text=e.Message;}
    }
    private void Open()
    {
        if(list.SelectedItem is not Item item)return;
        if(item.Directory){Navigate(item.Path);return;}
        if(!File.Exists(item.Path)){status.Text="Fichier introuvable.";return;}
        try{Process.Start(new ProcessStartInfo("explorer.exe"){UseShellExecute=false,Arguments="/select,\""+item.Path+"\""});}
        catch(Exception e){status.Text=e.Message;}
    }
}
