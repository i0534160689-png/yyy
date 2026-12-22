using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;

sealed class Station : Window
{
    readonly TextBox editor = new() {
        AcceptsReturn=true, TextWrapping=TextWrapping.Wrap, FontSize=23,
        Padding=new Thickness(28), BorderThickness=new Thickness(0), Background=Brushes.Transparent, Foreground=Brushes.WhiteSmoke, CaretBrush=Brushes.Aquamarine,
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
            return window.editor.Text.Length==0 && !window.editor.CanUndo && IsExitShortcut(Key.F4,ModifierKeys.Alt) && IsExitShortcut(Key.LWin,ModifierKeys.None) && !IsExitShortcut(Key.C,ModifierKeys.Control) ? 0 : 1;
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
        ShowInTaskbar=false;
        Background=Ink("#0B101B");
        FontFamily=new FontFamily("Segoe UI");
        var page=new DockPanel {Margin=new Thickness(40)};
        Content=page;
        var header=new StackPanel {Margin=new Thickness(0,0,0,26)};
        header.Children.Add(new TextBlock {Text="TORAH  /  WORKSPACE",FontSize=15,FontWeight=FontWeights.SemiBold,Foreground=Ink("#5EEAD4"),FlowDirection=FlowDirection.LeftToRight,HorizontalAlignment=HorizontalAlignment.Right});
        header.Children.Add(new TextBlock {Text="סביבת הכתיבה שלך",FontSize=36,FontWeight=FontWeights.SemiBold,Foreground=Brushes.White,Margin=new Thickness(0,8,0,4)});
        header.Children.Add(new TextBlock {Text="כתיבה נקייה  •  שמירה לכונן נשלף",FontSize=16,Foreground=Ink("#94A3B8")});
        DockPanel.SetDock(header,Dock.Top);
        page.Children.Add(header);
        var bar=new WrapPanel {Margin=new Thickness(0,20,0,0)};
        DockPanel.SetDock(bar,Dock.Bottom);
        page.Children.Add(bar);
        void Add(string title,Action action){
            var primary=title.StartsWith("שמירה");
            var button=new Button {Content=title,FontSize=17,FontWeight=FontWeights.SemiBold,
                Background=Ink(primary?"#5EEAD4":"#243247"),Foreground=primary?Ink("#0B101B"):Brushes.White,
                BorderThickness=new Thickness(0),Padding=new Thickness(24,14,24,14),
                Margin=new Thickness(0,0,10,0),Cursor=System.Windows.Input.Cursors.Hand};
            var frame=new FrameworkElementFactory(typeof(Border));
            frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(14));
            frame.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});
            var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            presenter.SetValue(FrameworkElement.MarginProperty,new Thickness(24,14,24,14));
            frame.AppendChild(presenter);
            button.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};
            button.MouseEnter+=(_,_)=>button.Opacity=.85;
            button.MouseLeave+=(_,_)=>button.Opacity=1;
            button.Click+=(_,_)=>action();
            bar.Children.Add(button);
        }
        Add("שמירה לדיסק נשלף",Save);
        Add("סיום וניקוי",()=>{
            if(MessageBox.Show(this,"למחוק את הטקסט מהעמדה?","סיום",MessageBoxButton.YesNo,
                MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes) Reset();
        });
        bar.Children.Add(status);
        var surface=new Border {Background=Ink("#151E2D"),BorderBrush=Ink("#29374A"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(20),Padding=new Thickness(12),Child=editor};
        page.Children.Add(surface);
        editor.TextChanged+=(_,_)=>status.Text="שינויים שטרם נשמרו";
        PreviewKeyDown+=(_,e)=>{
            last=DateTime.UtcNow;
            var key=e.Key==Key.System?e.SystemKey:e.Key;
            if(IsExitShortcut(key,Keyboard.Modifiers)) e.Handled=true;
        };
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
    static bool IsExitShortcut(Key key, ModifierKeys mods) =>
        key is Key.LWin or Key.RWin or Key.F10 or Key.Apps ||
        mods.HasFlag(ModifierKeys.Windows) ||
        (mods.HasFlag(ModifierKeys.Alt) && key is Key.F4 or Key.Tab or Key.Escape or Key.Space) ||
        (mods.HasFlag(ModifierKeys.Control) && key==Key.Escape);
    static SolidColorBrush Ink(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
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