using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace WarLikeOSW;
internal sealed class ControlWindow : Window
{
    private sealed record Preferences(bool Topmost=false, string Accent="Forest");
    private static readonly string PathName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"WarLikeOSW","preferences.json");
    private static Preferences Read(){try{return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(PathName))??new();}catch{return new();}}
    private static void Save(Preferences preferences)
    {
        string temporary = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(preferences));
            File.Move(temporary, PathName, true);
        }
        finally { try { File.Delete(temporary); } catch (IOException) {} catch (UnauthorizedAccessException) {} }
    }
    internal static void Apply(Window window)
    {
        var p=Read(); Apply(window,p);
    }
    private static void Apply(Window window, Preferences p)
    {
        window.Topmost=p.Topmost;
        window.Background=new SolidColorBrush(p.Accent switch{"Slate"=>Color.FromRgb(30,39,53),"Charcoal"=>Color.FromRgb(29,29,29),_=>Color.FromRgb(23,33,27)});
    }
    public ControlWindow(Window owner)
    {
        Owner=owner;Title="Centre de contrôle";Width=480;Height=380;
        var p=Read();var panel=new StackPanel{Margin=new Thickness(20)};
        var top=new CheckBox{Content="Garder OSW au premier plan",IsChecked=p.Topmost,Margin=new Thickness(0,8,0,12)};
        var colors=new ComboBox{ItemsSource=new[]{"Forest","Slate","Charcoal"},SelectedItem=p.Accent,Margin=new Thickness(0,0,0,12)};
        if(colors.SelectedIndex<0)colors.SelectedIndex=0;
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap};
        void Add(string label,Action action){var b=new Button{Content=label,Padding=new Thickness(8),Margin=new Thickness(0,0,0,8)};b.Click+=(_,_)=>action();panel.Children.Add(b);}
        panel.Children.Add(top);panel.Children.Add(new TextBlock{Text="Fond du workspace"});panel.Children.Add(colors);
        Add("Appliquer et enregistrer",()=>{try{var next=new Preferences(top.IsChecked==true,colors.SelectedItem as string??"Forest");Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);Save(next);Apply(owner,next);status.Text="Préférences enregistrées.";}catch(Exception e){status.Text=e.Message;}});
        foreach(var item in new[]{("Affichage","ms-settings:display"),("Son","ms-settings:sound"),("Réseau","ms-settings:network"),("Applications","ms-settings:appsfeatures")})
            Add(item.Item1,()=>{try{Process.Start(new ProcessStartInfo(item.Item2){UseShellExecute=true});}catch(Exception e){status.Text=e.Message;}});
        panel.Children.Add(status);Content=new ScrollViewer{Content=panel};
    }
}
