using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace WarLikeOSW;
internal sealed class DiagnosticsWindow : Window
{
    private readonly TextBlock report=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(8)};
    private readonly ListBox events=new();
    private readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(10)};
    private bool busy,closed;
    private string? lastError;
    public DiagnosticsWindow()
    {
        Title="Notifications et diagnostics";Width=650;Height=480;MinWidth=420;MinHeight=300;
        var root=new DockPanel{Margin=new Thickness(12)};
        var bar=new WrapPanel();DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
        void Add(string label,Action action){var b=new Button{Content=label,Padding=new Thickness(8),Margin=new Thickness(3)};b.Click+=(_,_)=>action();bar.Children.Add(b);}
        Add("Actualiser",async()=>await Refresh());
        Add("Copier le diagnostic",()=>{try{Clipboard.SetText(report.Text);Notify("Diagnostic copié.");}catch(Exception e){Notify(e.Message);}});
        Add("Effacer les notifications",()=>events.Items.Clear());
        DockPanel.SetDock(report,Dock.Top);root.Children.Add(report);
        root.Children.Add(events);Content=root;
        timer.Tick+=async(_,_)=>await Refresh();
        Loaded+=async(_,_)=>{timer.Start();Notify("Centre de diagnostics ouvert.");await Refresh();};
        Closed+=(_,_)=>{closed=true;timer.Stop();};
    }
    private void Notify(string message){if(closed)return;events.Items.Insert(0,$"{DateTime.Now:HH:mm:ss} — {message}");while(events.Items.Count>100)events.Items.RemoveAt(events.Items.Count-1);}
    private async Task Refresh()
    {
        if(busy||closed)return;busy=true;
        try
        {
            var snapshot=await Task.Run(()=>{
                using var process=Process.GetCurrentProcess();
                var lines=new List<string>{
                    "Windows : "+Environment.OSVersion.VersionString,
                    ".NET : "+Environment.Version,
                    "Processeurs logiques : "+Environment.ProcessorCount,
                    "Mémoire du processus OSW : "+(process.WorkingSet64/1048576)+" Mio",
                    "Architecture : "+System.Runtime.InteropServices.RuntimeInformation.OSArchitecture};
                var warnings=new List<string>();
                foreach(var drive in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed))
                {try{if(!drive.IsReady)continue;long free=drive.AvailableFreeSpace,total=drive.TotalSize;lines.Add($"{drive.Name} : {free/1073741824} Gio libres / {total/1073741824} Gio");if(total>0&&(double)free/total<0.1)warnings.Add($"{drive.Name} : moins de 10 % d’espace disponible.");}catch(IOException){}catch(UnauthorizedAccessException){}}
                return (string.Join(Environment.NewLine,lines),string.Join(" ",warnings));
            });
            if(closed)return;
            report.Text=snapshot.Item1;
            if(snapshot.Item2!=lastError){if(snapshot.Item2.Length>0)Notify(snapshot.Item2);else if(lastError?.Length>0)Notify("Alerte stockage levée.");lastError=snapshot.Item2;}
        }
        catch(Exception e){Notify("Diagnostic indisponible : "+e.Message);}
        finally{busy=false;}
    }
}
