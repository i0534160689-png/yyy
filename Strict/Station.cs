using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

sealed class Station : Window
{
    readonly TextBox editor = new() {
        AcceptsReturn=true, TextWrapping=TextWrapping.Wrap, FontSize=23,
        Padding=new Thickness(32), BorderThickness=new Thickness(0),
        VerticalScrollBarVisibility=ScrollBarVisibility.Auto, AllowDrop=false,
        ContextMenu=null, MaxLength=500000, UndoLimit=50
    };
    readonly TextBlock status = new() {Foreground=Brushes.Aquamarine, FontSize=17, Margin=new Thickness(12)};
    DateTime last = DateTime.UtcNow;
    [STAThread]
    static int Main(string[] args)
    {
        var app = new Application();
        var window = new Station();
        if(args.Length==1 && args[0]=="--test"){
            window.editor.Text="בדיקה";
            window.Reset();
            return window.editor.Text.Length==0 && !window.editor.CanUndo ? 0 : 1;
        }
        return app.Run(window);
    }
    Station()
    {
        Title="Torah Station";
        FlowDirection=FlowDirection.RightToLeft;
        WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;
        WindowState=WindowState.Maximized;
        Background=new SolidColorBrush(Color.FromRgb(13,32,49));
        FontFamily=new FontFamily("Segoe UI");
        var page=new DockPanel {Margin=new Thickness(36)};
        Content=page;
        var header=new TextBlock {Text="עמדת כתיבה     /     TORAH",FontSize=30,
            FontWeight=FontWeights.Bold,Foreground=Brushes.White,Margin=new Thickness(0,0,0,22)};
        DockPanel.SetDock(header,Dock.Top);
        page.Children.Add(header);
        var bar=new WrapPanel {Margin=new Thickness(0,18,0,0)};
        DockPanel.SetDock(bar,Dock.Bottom);
        page.Children.Add(bar);
        void Add(string title,Action action){
            var button=new Button {Content=title,FontSize=17,Background=Brushes.Aquamarine,
                Foreground=Background,BorderThickness=new Thickness(0),Padding=new Thickness(20,10,20,10),
                Margin=new Thickness(0,0,10,0)};
            button.Click+=(_,_)=>action();
            bar.Children.Add(button);
        }
        Add("שמירה לדיסק נשלף",Save);
        Add("סיום וניקוי",()=>{
            if(MessageBox.Show(this,"למחוק את הטקסט מהעמדה?","סיום",MessageBoxButton.YesNo,
                MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes) Reset();
        });
        bar.Children.Add(status);
        page.Children.Add(editor);
        editor.TextChanged+=(_,_)=>status.Text="שינויים שטרם נשמרו";
        PreviewKeyDown+=(_,_)=>last=DateTime.UtcNow;
        PreviewMouseDown+=(_,_)=>last=DateTime.UtcNow;
        Closing+=(_,e)=>e.Cancel=true;
        Application.Current.SessionEnding+=(_,_)=>Environment.Exit(0);
        var timer=new DispatcherTimer {Interval=TimeSpan.FromSeconds(10)};
        timer.Tick+=(_,_)=>{
            if(DateTime.UtcNow-last>=TimeSpan.FromMinutes(10)) Reset();
        };
        timer.Start();
        Reset();
    }
    void Reset(){
        editor.IsUndoEnabled=false;
        editor.Clear();
        editor.IsUndoEnabled=true;
        last=DateTime.UtcNow;
        status.Text="הטקסט יימחק לאחר 10 דקות ללא הקלדה או לחיצה";
        editor.Focus();
    }
    void Save(){
        try{
            var drives=DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Removable && d.IsReady).ToArray();
            if(drives.Length!=1){status.Text="יש לחבר כונן נשלף אחד בלבד";return;}
            string name="Torah-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..6]+".txt";
            using(var stream=new FileStream(Path.Combine(drives[0].Name,name),FileMode.CreateNew,FileAccess.Write))
            using(var writer=new StreamWriter(stream,System.Text.Encoding.UTF8)){
                writer.Write(editor.Text);
                writer.Flush();
                stream.Flush(true);
            }
            status.Text="נשמר  "+name;
        }catch(Exception){status.Text="השמירה נכשלה. הטקסט עדיין בעורך";}
    }
}