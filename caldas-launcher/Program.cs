using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Collections.Generic;

namespace Caldas;
internal sealed partial class Launcher {
    [STAThread] public static int Main(string[] args) {
        bool verify=args.Length==1&&args[0]=="--selftest";
        string testPath=Path.Combine(AppContext.BaseDirectory,"check-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"));
        using var mutex=new Mutex(true,verify?Guid.NewGuid().ToString():"Local\\CaldasLauncher1",out var first);
        if(!first)return 1;
        try {
            var app=new Application();
            var model=new Profile(verify?testPath:null);
            var view=new Launcher(model,verify);
            if(verify) {
                view.Check(testPath);
                File.WriteAllText(Path.Combine(testPath,"passed.txt"),"PASS");
                return 0;
            }
            return app.Run(view);
        } catch(Exception e) {
            if(verify){Directory.CreateDirectory(testPath);File.WriteAllText(Path.Combine(testPath,"failed.txt"),e.ToString());}
            else MessageBox.Show(e.Message,"Caldas",MessageBoxButton.OK,MessageBoxImage.Error);
            return 2;
        }
    }
    static IEnumerable<T> Walk<T>(DependencyObject root) where T:DependencyObject {
        if(root is T value)yield return value;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var item in Walk<T>(VisualTreeHelper.GetChild(root,i)))yield return item;
    }
    void Capture(string dir,string name,int w=1150,int h=785) {
        var size=new Size(w,h);
        shell.Measure(size);shell.Arrange(new Rect(size));shell.UpdateLayout();
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen())dc.DrawRectangle(Paint(BackgroundInk),null,new Rect(size));
        bitmap.Render(visual);bitmap.Render(shell);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var dest=File.Create(Path.Combine(dir,name+".png"));encoder.Save(dest);
    }
    void Check(string dir) {
        static void Assert(bool ok,string key){if(!ok)throw new InvalidOperationException(key);}
        Assert(!p.PT,"English default");
        for(int n=0;n<5;n++){Go(n);Capture(dir,"en-"+n);}
        Walk<ComboBox>(page).First().SelectedIndex=1;
        Assert(p.PT&&new Profile(dir).PT,"Portuguese persistence");
        for(int n=0;n<5;n++){Go(n);Capture(dir,"pt-"+n);}
        Walk<ComboBox>(page).First().SelectedIndex=0;
        Assert(!p.PT&& !new Profile(dir).PT,"English persistence");
        Go(1);Capture(dir,"small-graphics",910,645);
        var original=File.ReadAllText(p.Ini);
        var fps=Walk<ComboBox>(page).First(x=>AutomationProperties.GetName(x)=="Frame rate limit");
        fps.SelectedIndex=4;Assert(p.Pic("frame_rate")=="60","fps 60");
        fps.SelectedIndex=0;Assert(p.Pic("frame_rate")=="default","fps default");
        File.WriteAllText(p.Ini,original);
        string save=Path.Combine(p.Title,"saves");Directory.CreateDirectory(save);
        var marker=Path.Combine(save,"caldas-fixture");
        File.WriteAllText(marker,"A");
        var backup=p.Backup("manual");
        File.WriteAllText(marker,"B");p.Restore(backup);
        Assert(File.ReadAllText(marker)=="A"&&p.Backups().Length==2,"restore and rollback");
        var dummy=Path.Combine(dir,"fixture.asi");File.WriteAllText(dummy,"not executable");
        p.Install(dummy);Assert(p.Plugins().Single().EndsWith(".off"),"disabled");
        p.ToggleMod(p.Plugins().Single());Assert(p.Plugins().Single().EndsWith(".asi"),"enabled");
        p.ToggleMod(p.Plugins().Single());Assert(!p.On("mods"),"master");
        Go(0);Capture(dir,"small",910,645);
        var launch=p.Command(false);
        Assert(launch.ArgumentList.Contains("--execute")&&launch.Environment["LARP_DATA_DIR"]==p.Data&&launch.Environment["LARP_NO_MODS"]=="1","plan");
        var check=p.Command(true);Assert(!check.ArgumentList.Contains("--execute"),"preflight only");
        Task.Run(()=>p.Run(true)).GetAwaiter().GetResult();
    }
}
