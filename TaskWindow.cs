using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace WarLikeOSW;
internal sealed class TaskWindow : Window
{
    private record TaskEntry(IntPtr Handle, uint Pid, string Title) { public override string ToString() => Title; }
    private delegate bool EnumCallback(IntPtr hwnd, IntPtr data);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumCallback callback, IntPtr data);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int max);
    [DllImport("user32.dll")] private static extern bool ShowWindowAsync(IntPtr hwnd, int command);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    private readonly ListBox list = new();
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(3) };
    public TaskWindow()
    {
        Title="Fenêtres ouvertes"; Width=600; Height=420; MinWidth=400; MinHeight=280;
        var panel=new DockPanel { Margin=new Thickness(12) };
        var actions=new WrapPanel(); DockPanel.SetDock(actions,Dock.Top); panel.Children.Add(actions);
        void Add(string name, Action action) { var b=new Button {Content=name, Margin=new Thickness(3), Padding=new Thickness(8)}; b.Click+=(_,_)=>action(); actions.Children.Add(b); }
        Add("Actualiser",Refresh); Add("Activer",()=>Act(9,true)); Add("Minimiser",()=>Act(6,false)); Add("Maximiser",()=>Act(3,true)); Add("Restaurer",()=>Act(9,false));
        DockPanel.SetDock(status,Dock.Bottom); panel.Children.Add(status); panel.Children.Add(list); Content=panel;
        list.MouseDoubleClick+=(_,e)=>{if(e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(list,source) is ListBoxItem)Act(9,true);}; timer.Tick+=(_,_)=>Refresh(); Loaded+=(_,_)=>{Refresh();timer.Start();}; Closed+=(_,_)=>timer.Stop();
    }
    private void Refresh()
    {
        var selected=(list.SelectedItem as TaskEntry)?.Handle;
        var items=new List<TaskEntry>();
        EnumWindows((hwnd,_)=>{ if(!IsWindowVisible(hwnd))return true; GetWindowThreadProcessId(hwnd,out uint pid); if(pid==(uint)Environment.ProcessId)return true;
            var title=new StringBuilder(512); if(GetWindowText(hwnd,title,title.Capacity)>0)items.Add(new(hwnd,pid,title.ToString())); return true; },IntPtr.Zero);
        list.ItemsSource=items.OrderBy(i=>i.Title,StringComparer.CurrentCultureIgnoreCase).ToList();
        list.SelectedItem=items.FirstOrDefault(i=>i.Handle==selected);
    }
    private void Act(int command,bool activate)
    {
        if(list.SelectedItem is not TaskEntry item || !IsWindow(item.Handle)){status.Text="Sélectionne une fenêtre encore ouverte.";return;}
        GetWindowThreadProcessId(item.Handle,out uint currentPid);
        if(currentPid!=item.Pid || currentPid==0){status.Text="La fenêtre a changé. Actualise la liste.";Refresh();return;}
        bool shown=ShowWindowAsync(item.Handle,command); bool focused=!activate || SetForegroundWindow(item.Handle);
        status.Text=shown&&focused?"Commande envoyée.":"Windows a refusé la commande ou l’activation.";
    }
}
