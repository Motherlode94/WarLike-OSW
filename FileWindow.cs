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
        Add("Nouveau dossier",()=>Manage("create"));
        Add("Renommer",()=>Manage("rename"));
        Add("Copier fichier",()=>Manage("copy"));
        Add("Déplacer",()=>Manage("move"));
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
    private bool busy;
    private string? Ask(string title,string initial)
    {
        var dialog=new Window{Title=title,Owner=this,Width=480,Height=160,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};
        var stack=new StackPanel{Margin=new Thickness(12)};
        var input=new TextBox{Text=initial,Margin=new Thickness(0,0,0,10)};
        var ok=new Button{Content="Confirmer",IsDefault=true,Padding=new Thickness(8)};
        ok.Click+=(_,_)=>dialog.DialogResult=true;
        stack.Children.Add(input);stack.Children.Add(ok);dialog.Content=stack;
        dialog.Loaded+=(_,_)=>{input.Focus();input.SelectAll();};
        return dialog.ShowDialog()==true?input.Text:null;
    }
    private static bool ValidName(string name)=>!string.IsNullOrWhiteSpace(name)&&name!="."&&name!=".."&&name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars())<0&&name==name.TrimEnd(' ','.');
    private async void Manage(string action)
    {
        if(busy||current.Length==0)return;
        string folder=current;
        var item=list.SelectedItem as Item;
        if(action!="create"&&item==null)return;
        if(action=="copy"&&item!.Directory){status.Text="Copie de dossiers non disponible.";return;}
        string? value=Ask(action switch{"create"=>"Nom du nouveau dossier","rename"=>"Nouveau nom",_=>"Chemin absolu de destination"},action=="rename"?System.IO.Path.GetFileName(item!.Path):action=="create"?"Nouveau dossier":folder);
        if(value==null)return;
        try
        {
            string target;
            if(action=="create"||action=="rename")
            {
                if(!ValidName(value))throw new IOException("Nom invalide.");
                target=System.IO.Path.Combine(folder,value);
            }
            else
            {
                if(!System.IO.Path.IsPathFullyQualified(value)||!Directory.Exists(value))throw new IOException("Choisir un dossier existant.");
                target=System.IO.Path.Combine(value,System.IO.Path.GetFileName(item!.Path));
            }
            if(MessageBox.Show(this,"Confirmer : "+target,Title,MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            busy=true;
            await Task.Run(()=>{
                if(File.Exists(target)||Directory.Exists(target))throw new IOException("La destination existe déjà. Aucun écrasement.");
                if(action=="create"){Directory.CreateDirectory(target);return;}
                if(action=="copy"){File.Copy(item!.Path,target,false);return;}
                if(item!.Directory)Directory.Move(item.Path,target);else File.Move(item.Path,target,false);
            });
            if(current==folder)Navigate(folder);
            status.Text="Opération terminée.";
        }
        catch(Exception e){status.Text=e.Message;}
        finally{busy=false;}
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
