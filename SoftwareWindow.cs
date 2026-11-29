using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace WarLikeOSW;
internal sealed class SoftwareWindow : Window
{
    private sealed record Product(string Name,string Version,string Publisher) { public override string ToString()=>Name+"  ·  "+Version+"  ·  "+Publisher; }
    private readonly ListBox list=new();
    private readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    private bool loading,closed;
    public SoftwareWindow()
    {
        Title="Logiciels WarLike";Width=720;Height=480;
        var root=new DockPanel{Margin=new Thickness(12)};
        var bar=new WrapPanel();DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
        void Add(string label,Action action){var b=new Button{Content=label,Margin=new Thickness(3),Padding=new Thickness(8)};b.Click+=(_,_)=>action();bar.Children.Add(b);}
        Add("Actualiser",async()=>await Refresh());
        Add("Installer OSW",()=>Open("https://github.com/Motherlode94/WarLike-OSW/releases"));
        Add("Catalogue WarLike",()=>Open("https://warlike-hub.pages.dev/"));
        Add("Vérifier OSW",()=>new UpdateWindow{Owner=this}.Show());
        Add("Désinstaller via Windows",()=>Open("ms-settings:appsfeatures"));
        DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);root.Children.Add(list);Content=root;
        Loaded+=async(_,_)=>await Refresh();Closed+=(_,_)=>closed=true;
    }
    private void Open(string target){try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}catch(Exception e){status.Text=e.Message;}}
    private async Task Refresh()
    {
        if(loading||closed)return;loading=true;status.Text="Inventaire des logiciels…";
        try
        {
            var products=await Task.Run(()=>{
                var result=new List<Product>();
                foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
                foreach(var view in new[]{RegistryView.Registry32,RegistryView.Registry64})
                {
                    try{
                        using var root=RegistryKey.OpenBaseKey(hive,view);
                        using var key=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                        if(key==null)continue;
                        foreach(var sub in key.GetSubKeyNames())
                        {
                            try{
                                using var entry=key.OpenSubKey(sub);
                                string name=entry?.GetValue("DisplayName") as string??"";
                                string publisher=entry?.GetValue("Publisher") as string??"";
                                if(!name.StartsWith("WarLike",StringComparison.OrdinalIgnoreCase)&&!string.Equals(publisher,"WarLike",StringComparison.OrdinalIgnoreCase))continue;
                                result.Add(new(name,entry?.GetValue("DisplayVersion") as string??"Version inconnue",publisher));
                            }catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}catch(IOException){}
                        }
                    }catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}catch(IOException){}
                }
                return result.Distinct().OrderBy(p=>p.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
            });
            if(closed)return;list.ItemsSource=products;
            status.Text=$"{products.Count} logiciel(s) enregistré(s) dans Windows. Les services web ne sont pas comptés.";
        }catch(Exception e){if(!closed)status.Text=e.Message;}
        finally{loading=false;}
    }
}
