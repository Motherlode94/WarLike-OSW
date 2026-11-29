using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
namespace WarLikeOSW;
internal sealed class UpdateWindow : Window
{
    private static readonly HttpClient Client=new(){Timeout=TimeSpan.FromSeconds(15)};
    private const string Api="https://api.github.com/repos/Motherlode94/WarLike-OSW/releases/latest";
    private const string Releases="https://github.com/Motherlode94/WarLike-OSW/releases";
    private readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)};
    private readonly Button check=new(){Content="Vérifier maintenant",Padding=new Thickness(10)};
    private readonly CancellationTokenSource lifetime=new();
    private readonly Version installed=Assembly.GetExecutingAssembly().GetName().Version??new Version(0,0,0);
    static UpdateWindow(){Client.DefaultRequestHeaders.UserAgent.ParseAdd("WarLikeOSW/1.0");Client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");}
    public UpdateWindow()
    {
        Title="Mises à jour WarLike OSW"; Width=500; Height=280;
        var panel=new StackPanel{Margin=new Thickness(20)};
        panel.Children.Add(new TextBlock{Text=$"Version installée : {installed.ToString(3)}",FontWeight=FontWeights.Bold});
        panel.Children.Add(status);panel.Children.Add(check);
        var release=new Button{Content="Ouvrir les versions officielles",Padding=new Thickness(10),Margin=new Thickness(0,8,0,0)};
        release.Click+=(_,_)=>{try{Process.Start(new ProcessStartInfo(Releases){UseShellExecute=true});}catch(Exception e){status.Text=e.Message;}};
        panel.Children.Add(release);Content=panel;
        check.Click+=async(_,_)=>await CheckAsync();
        Loaded+=async(_,_)=>await CheckAsync();
        Closed+=(_,_)=>{lifetime.Cancel();};
    }
    private async Task CheckAsync()
    {
        if(!check.IsEnabled)return;check.IsEnabled=false;status.Text="Recherche d’une version officielle…";
        try{
            using var response=await Client.GetAsync(Api,lifetime.Token);
            if(response.StatusCode==System.Net.HttpStatusCode.NotFound){status.Text="Aucune version publique disponible, ou dépôt non accessible.";return;}
            response.EnsureSuccessStatusCode();
            using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync(lifetime.Token));
            if(!json.RootElement.TryGetProperty("tag_name",out var tag)||!Version.TryParse(tag.GetString()?.TrimStart('v','V'),out var remote)||remote is null){status.Text="Version distante non reconnue.";return;}
            var local=new Version(installed.Major,installed.Minor,Math.Max(0,installed.Build),Math.Max(0,installed.Revision));
            var latest=new Version(remote.Major,remote.Minor,Math.Max(0,remote.Build),Math.Max(0,remote.Revision));
            status.Text=latest>local?$"Version {remote} disponible. Ouvre la page officielle pour installer la mise à jour.":"Tu disposes de la dernière version stable connue.";
        }catch(OperationCanceledException){if(!lifetime.IsCancellationRequested)status.Text="Délai de connexion dépassé.";}
        catch(Exception e){status.Text="Vérification impossible : "+e.Message;}
        finally{if(!lifetime.IsCancellationRequested)check.IsEnabled=true;}
    }
}
