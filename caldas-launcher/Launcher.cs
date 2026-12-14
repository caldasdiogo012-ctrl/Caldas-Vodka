// Caldas launcher, GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Shell;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using Microsoft.Win32;


using IOPath=System.IO.Path;

namespace Caldas;
internal sealed partial class Launcher:Window {
    const string BackgroundInk="#0E1019", Bright="#F9F9FF",Dim="#A5ABC3", PanelFill="#191C2A",Stroke="#2A2D40",Coral="#FF8981";
    const string Clear="#00000000";
    static SolidColorBrush Paint(string hex) {
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;
    }
    readonly Profile p;
    string T(string en,string pt)=>p.T(en,pt);
    int current;
    bool working;
    readonly Grid shell=new();
    readonly ContentControl page=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch};
    readonly ContentControl status=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch};
    readonly ContentControl menu=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch};
    readonly DispatcherTimer toastTimer=new(){Interval=TimeSpan.FromSeconds(4)};
    readonly ImageBrush scene;
    readonly BitmapImage logo;
    bool test;
    static readonly string[] navIcon={"\uE80F","\uE7F4","\uECAA","\uE74E","\uE713"};
    string[] Tabs=>new[]{T("Home","Início"),T("Graphics","Gráficos"),"Mods","Saves",T("Settings","Definições")};
    public Launcher(Profile profile,bool testing) {
        p=profile;test=testing;
        Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/Skin.xaml")});
        Title="Caldas Launcher";FontFamily=new FontFamily("Segoe UI");FontSize=14;
        Background=Paint(BackgroundInk);Foreground=Paint(Bright);
        Width=Math.Min(1150,SystemParameters.WorkArea.Width-36);
        Height=Math.Min(785,SystemParameters.WorkArea.Height-30);
        MinWidth=Math.Min(900,Width);MinHeight=Math.Min(635,Height);
        WindowStyle=WindowStyle.None;
        WindowChrome.SetWindowChrome(this,new WindowChrome {CaptionHeight=0,ResizeBorderThickness=new Thickness(6),CornerRadius=new CornerRadius(0),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
        WindowStartupLocation=WindowStartupLocation.CenterScreen;UseLayoutRounding=true;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        logo=new BitmapImage(new Uri("pack://application:,,,/Mark.ico"));Icon=logo;
        scene=new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/Drive.png"))){Stretch=System.Windows.Media.Stretch.UniformToFill,AlignmentX=AlignmentX.Center,AlignmentY=AlignmentY.Center};
        scene.Freeze();
        shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(76)});
        shell.RowDefinitions.Add(new RowDefinition());
        shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(54)});
        shell.Children.Add(menu);Grid.SetRow(page,1);Grid.SetRow(status,2);
        shell.Children.Add(page);shell.Children.Add(status);Content=shell;
        toastTimer.Tick+=(_,_)=>{toastTimer.Stop();Footer();};
        Closing+=(_,e)=>{if(working){e.Cancel=true;WindowState=WindowState.Minimized;}};
        StateChanged+=(_,_)=>shell.Margin=WindowState==WindowState.Maximized?new Thickness(7):new Thickness(0);
        PreviewKeyDown+=(_,e)=>{
            if(working)return;
            if(e.Key==Key.Escape&&current!=0)Go(0);
            if(e.Key==Key.F5)Go(current);
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key>=Key.D1&&e.Key<=Key.D5)Go(e.Key-Key.D1);
        };
        Go(0);
    }
    static TextBlock Text(string text,double size=14,string color=Bright,bool bold=false) =>
        new(){Text=text,FontSize=size,Foreground=Paint(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    static TextBlock IconText(string glyph,double size=17,string color=Bright) {
        var x=Text(glyph,size,color);x.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");return x;
    }
    static StackPanel Stack(params UIElement[] children) {
        var s=new StackPanel();foreach(var c in children)s.Children.Add(c);return s;
    }
    static StackPanel Line(params UIElement[] children){
        var s=Stack(children);s.Orientation=Orientation.Horizontal;s.VerticalAlignment=VerticalAlignment.Center;return s;
    }
    static Border Gap(double x,double y=0)=>new(){Width=x,Height=y};
    static Border Box(UIElement child,string bg=PanelFill,double radius=12,double pad=0,string border=Stroke) =>
        new(){Background=Paint(bg),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad),BorderThickness=new Thickness(border==Clear?0:1),BorderBrush=Paint(border),Child=child};
    static Grid Pair(FrameworkElement left,FrameworkElement right) {
        var grid=new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        Grid.SetColumn(right,1);grid.Children.Add(left);grid.Children.Add(right);return grid;
    }
    static void Label(DependencyObject el,string text)=>AutomationProperties.SetName(el,text);
    void Safe(Action a) {
        try{a();}catch(Exception ex){if(test)throw;MessageBox.Show(this,ex.Message,"Caldas",MessageBoxButton.OK,MessageBoxImage.Warning);Go(current);}
    }
    Button Btn(object content,Action click,string bg="#25283A",string border="#383C52",double pad=16) {
        var b=new Button{Content=content,Background=Paint(bg),BorderBrush=Paint(border),Padding=new Thickness(pad,10,pad,10)};
        b.Click+=(_,_)=>Safe(click);return b;
    }
    Button ActionBtn(string text,string glyph,Action click,bool primary=false) {
        var tone=primary?"#221724":Bright;
        var b=Btn(Line(IconText(glyph,16,tone),Gap(9),Text(text,14,tone,true)),click,primary?Coral:"#26293C",primary?Clear:"#383B50");
        Label(b,text);return b;
    }
    void Header() {
        var grid=new Grid{Margin=new Thickness(24,0,14,0),Background=Brushes.Transparent};
        grid.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2)Maximize();else if(e.LeftButton==MouseButtonState.Pressed)DragMove();};
        var brand=Text("CALDAS",23,Bright,true);brand.FontFamily=new FontFamily("Segoe UI Black");brand.FontStyle=FontStyles.Italic;
        var logotype=Line(new Image{Source=logo,Width=40,Height=40},Gap(8),brand);
        logotype.HorizontalAlignment=HorizontalAlignment.Left;grid.Children.Add(logotype);
        var tabs=Line();tabs.HorizontalAlignment=HorizontalAlignment.Center;tabs.Margin=new Thickness(34,0,0,0);
        for(int i=0;i<5;i++){
            int n=i;var col=n==current?Coral:Dim;
            var tab=Btn(Line(IconText(navIcon[n],16,col),Gap(8),Text(Tabs[n],14,col,true)),()=>{if(!working)Go(n);},Clear,Clear,Width<1030?9:15);
            Label(tab,Tabs[n]);tab.Height=44;
            var slot=new Grid{Height=76};slot.Children.Add(tab);
            if(n==current)slot.Children.Add(new Border{Background=Paint(Coral),VerticalAlignment=VerticalAlignment.Bottom,Height=3,CornerRadius=new CornerRadius(2),Margin=new Thickness(14,0,14,0)});
            tabs.Children.Add(slot);
        }
        grid.Children.Add(tabs);
        Button ControlButton(string glyph,string name,Action a) {
            var b=Btn(IconText(glyph,12,Dim),a,Clear,Clear,10);b.ToolTip=name;b.Width=36;b.Height=36;Label(b,name);return b;
        }
        var controls=Line(ControlButton("\uE921",T("Minimize","Minimizar"),()=>WindowState=WindowState.Minimized),
            ControlButton("\uE922",T("Maximize or restore","Maximizar ou restaurar"),Maximize),
            ControlButton("\uE8BB",T("Close","Fechar"),Close));
        controls.HorizontalAlignment=HorizontalAlignment.Right;
        grid.Children.Add(controls);
        menu.Content=new Border{Child=grid,BorderBrush=Paint(Stroke),BorderThickness=new Thickness(0,0,0,1)};
    }
    void Maximize()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    void Footer(string message="") {
        var ok=p.Problems().Length==0;
        var msg=message.Length>0?message:working?T("Session in progress","Sessão em curso"):ok?T("Ready to play","Pronto para jogar"):T("Check your installation in Settings","Verifica a instalação nas Definições");
        var dot=Box(Gap(8,8),message.Length>0?Coral:ok?"#6EE2B2":"#FFBF71",5,0,Clear);
        dot.VerticalAlignment=VerticalAlignment.Center;
        var footer=Pair(Line(dot,Gap(10),Text(msg,13,Dim)),Line(Text("CALDAS",11,Dim,true),Gap(9),Text("Preview 1",12,Dim),Gap(16),Text("·",16,Dim),Gap(16),IconText("\uE774",14,Dim),Gap(7),Text(p.PT?"PT":"EN",12,Dim,true)));
        footer.Margin=new Thickness(32,0,32,0);
        status.Content=new Border{BorderBrush=Paint(Stroke),BorderThickness=new Thickness(0,1,0,0),Child=footer};
    }
    void Toast(string message) {Footer(message);toastTimer.Stop();toastTimer.Start();}
    void Go(int section) {
        current=section;toastTimer.Stop();Header();Footer();
        if(section==0){page.Content=Home();return;}
        var body=new StackPanel{Margin=new Thickness(34,24,27,26)};
        var note=section switch {
            1=>T("Changes are saved automatically for your next launch.","As alterações são guardadas para o próximo arranque."),
            2=>T("Manage native plugins for your Caldas profile.","Gere os plugins nativos do perfil Caldas."),
            3=>T("Your Caldas progress is separate from the original VODKA profile.","O progresso do Caldas fica separado do perfil VODKA original."),
            _=>T("Choose your language, folders and startup preferences.","Escolhe o idioma, as pastas e as preferências de arranque.")};
        var launchBtn=ActionBtn(T("Play","Jogar"),"\uE768",()=>Launch(false),true);launchBtn.Height=43;launchBtn.VerticalAlignment=VerticalAlignment.Center;
        var top=Pair(Stack(Text(Tabs[section],30,Bright,true),Gap(0,5),Text(note,14,Dim)),
            launchBtn);
        top.Margin=new Thickness(0,0,0,20);body.Children.Add(top);
        switch(section){case 1:GraphicsPage(body);break;case 2:ModsPage(body);break;case 3:SavesPage(body);break;case 4:SettingsPage(body);break;}
        page.Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(0,0,5,0)};
    }
    FrameworkElement Home() {
        var g=new Grid{Margin=new Thickness(30,25,30,22)};
        g.RowDefinitions.Add(new RowDefinition());
        g.RowDefinitions.Add(new RowDefinition{Height=new GridLength(61)});
        g.RowDefinitions.Add(new RowDefinition{Height=new GridLength(118)});
        var hero=new Grid();
        var art=new Border{Background=scene,CornerRadius=new CornerRadius(19)};
        hero.Children.Add(art);
        var shade=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(207,13,14,32),0));
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(155,15,12,37),.29));
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(0,13,13,33),.62));
        hero.Children.Add(new Border{CornerRadius=new CornerRadius(19),Background=shade,BorderBrush=Paint("#30FFE3EA"),BorderThickness=new Thickness(1)});
        var label=Line(new Border{Width=27,Height=2,Background=Paint(Coral)},Gap(10),Text(T("CALDAS EDITION","EDIÇÃO CALDAS"),12,Coral,true));
        TextBlock Big(string text) {
            var title=Text(text,57);title.FontFamily=new FontFamily("Segoe UI Black");title.FontStyle=FontStyles.Italic;
            title.LineHeight=58;title.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;return title;
        }
        var second=Big("AUTO ");second.Inlines.Add(new System.Windows.Documents.Run("VI"){Foreground=Paint(Coral)});
        var play=ActionBtn(T("Play game","Jogar"),"\uE768",()=>Launch(false),true);
        play.Width=166;play.Height=48;
        play.Background=new LinearGradientBrush(Color.FromRgb(255,172,121),Color.FromRgb(255,114,126),0);
        var check=Btn(IconText("\uE9D5",20),()=>Launch(true),"#66292A43","#77F2ECFF",0);
        check.Width=48;check.Height=48;check.ToolTip=T("Verify installation","Verificar instalação");Label(check,check.ToolTip.ToString()!);
        var sub=Line(IconText("\uE7F4",16,"#DCDCED"),Gap(8),Text(p.Get("resolution").Replace("x"," × "),14,"#E7E5F8",true),Gap(14),Text("/",14,"#AEA8C4"),Gap(14),Text(p.Get("console")=="series-x"?"Series X":"Series S",14,"#E7E5F8",true));
        var intro=Stack(label,Gap(0,13),Big("GRAND THEFT"),second,Gap(0,15),sub,Gap(0,27),Line(play,Gap(10),check));
        var view=new Viewbox{Child=intro,Stretch=System.Windows.Media.Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(44,17,0,17),MaxWidth=438};
        hero.Children.Add(view);g.Children.Add(hero);
        var access=Text(T("Quick access","Acesso rápido"),19,Bright,true);access.Margin=new Thickness(1,2,0,0);
        Grid.SetRow(access,1);g.Children.Add(access);
        var cards=new UniformGrid{Rows=1,Columns=3,Margin=new Thickness(-7,0,-7,0)};
        Grid.SetRow(cards,2);g.Children.Add(cards);
        var mods=p.Plugins();int active=p.On("mods")?mods.Count(x=>!Profile.Disabled(x)):0;
        var up=p.Pic("upscaler");var desc=up is "off" or "default"?T("Game default","Predefinição do jogo"):up.ToUpperInvariant()+"  ·  "+ChoiceName(p.Pic("upscaler_mode"));
        var latest=LastSave();
        string[] values={desc,mods.Length==0?T("No mods installed","Sem mods instalados"):active+T(" active / "," ativos / ")+mods.Length,latest==null?T("No save data","Sem progresso"):T("Last save  ·  ","Último save  ·  ")+latest.Value.ToString("dd/MM  HH:mm")};
        string[] colors={"#FF9F88","#C6A7FF","#73D7D1"};
        for(int i=0;i<3;i++){
            int n=i+1;
            var mark=Box(IconText(navIcon[n],21,colors[i]),"#18"+colors[i][1..],11,12,Clear);
            mark.VerticalAlignment=VerticalAlignment.Center;
            var title=Stack(Text(Tabs[n],18,Bright,true),Gap(0,5),Text(values[i],13,Dim));title.VerticalAlignment=VerticalAlignment.Center;
            var content=Pair(Pair(mark,Gap(14)),title);
            content.ColumnDefinitions[0].Width=GridLength.Auto;
            content.ColumnDefinitions[1].Width=new GridLength(1,GridUnitType.Star);

            var card=Btn(Pair(content,IconText("\uE76C",13,Dim)),()=>Go(n),PanelFill,Stroke,0);
            card.Padding=new Thickness(19,5,19,5);card.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            card.Margin=new Thickness(7,0,7,0);Label(card,Tabs[n]);cards.Children.Add(card);
        }
        return g;
    }


    string ChoiceName(string key)=>key switch{
        "en"=>"English","pt"=>"Português","default"=>T("Default","Predefinição"),
        "series-s"=>"Series S","series-x"=>"Series X","off"=>T("Off","Desligado"),"on"=>T("On","Ligado"),
        "dlss"=>"NVIDIA DLSS","fsr"=>"AMD FSR","xess"=>"Intel XeSS","boost"=>"Boost",
        "borderless"=>T("Borderless","Sem margens"),"windowed"=>T("Windowed","Janela"),
        "native"=>T("Native","Nativo"),"quality"=>T("Quality","Qualidade"),"ultra quality"=>T("Ultra quality","Ultra qualidade"),
        "performance"=>T("Performance","Desempenho"),"balanced"=>T("Balanced","Equilibrado"),
        "ultra performance"=>T("Ultra performance","Ultra desempenho"),
        "full"=>T("Full","Completo"),"1 level down"=>T("One level down","Menos um nível"),"2 levels down"=>T("Two levels down","Menos dois níveis"),
        "2x"=>"2×","3x"=>"3×","4x"=>"4×",_=>key.Replace("x"," × ")};
    StackPanel Group(StackPanel body,string title) {
        var heading=Text(title.ToUpperInvariant(),12,Coral,true);heading.Margin=new Thickness(1,6,0,9);body.Children.Add(heading);
        var s=Stack();var box=Box(s,PanelFill,12,0);
        box.Margin=new Thickness(0,0,0,18);body.Children.Add(box);return s;
    }
    void Row(StackPanel group,string title,FrameworkElement action,string? desc=null) {
        var caption=Stack(Text(title,15,Bright,true));caption.VerticalAlignment=VerticalAlignment.Center;
        caption.Margin=new Thickness(0,0,22,0);
        if(!string.IsNullOrEmpty(desc)) {
            var info=Text(desc,13,Dim);info.Margin=new Thickness(0,4,0,0);info.ToolTip=desc;
            if(desc.Length>72&&!desc.Contains('\\'))info.TextWrapping=TextWrapping.Wrap;
            caption.Children.Add(info);
        }
        action.VerticalAlignment=VerticalAlignment.Center;
        var grid=Pair(caption,action);grid.MinHeight=36;
        group.Children.Add(new Border{Child=grid,Padding=new Thickness(19,10,19,10),BorderBrush=Paint(Stroke),BorderThickness=new Thickness(0,group.Children.Count==0?0:1,0,0)});
    }
    void Select(StackPanel group,string label,string key,string list,bool picture=false,string? note=null) {
        var values=(picture?"default|"+list:list).Split('|').ToList();
        string value=picture?p.Pic(key):p.Get(key);
        if(!values.Contains(value))values.Add(value);
        var box=new ComboBox{ItemsSource=values.Select(ChoiceName).ToArray(),SelectedIndex=values.IndexOf(value)};
        Label(box,label);
        box.SelectionChanged+=(_,_)=>Safe(()=>{
            if(box.SelectedIndex<0)return;
            var v=values[box.SelectedIndex];
            if(picture)p.Picture(key,v);else p.Set(key,v);
            if(key=="lang")Go(4);
            Toast(T("Changes saved","Alterações guardadas"));
        });
        Row(group,label,box,note);
    }
    void Switch(StackPanel s,string label,string key,string? desc=null) {
        var toggle=new CheckBox{IsChecked=p.On(key)};Label(toggle,label);
        toggle.Click+=(_,_)=>Safe(()=>{
            if(key=="mods"&&toggle.IsChecked==true&&!Ask(T("Enabled plugins will run with your Windows account. Only use files you trust. Continue?","Os plugins ativos serão executados com a tua conta do Windows. Usa apenas ficheiros de confiança. Continuar?"))) {
                toggle.IsChecked=false;return;
            }
            p.Set(key,toggle.IsChecked==true?"1":"0");Toast(T("Changes saved","Alterações guardadas"));
        });
        Row(s,label,toggle,desc);
    }
    void GraphicsPage(StackPanel body) {
        var display=Group(body,T("Display","Ecrã"));
        Select(display,T("Console profile","Perfil da consola"),"console","series-s|series-x");
        Select(display,T("Resolution","Resolução"),"resolution","1280x720|1280x800|1664x936|1680x1050|1920x1080|1920x1200|2560x1440|2560x1600|3440x1440|3840x2160|3840x2400");
        Select(display,T("Window mode","Modo de janela"),"display_mode","borderless|windowed",true);
        Select(display,T("Frame rate limit","Limite de FPS"),"frame_rate","20|30|40|60",true,T("Rendered frames before frame generation.","Fotogramas renderizados antes da geração adicional."));
        Switch(display,T("Vertical sync","Sincronização vertical"),"vsync");
        Select(display,"HDR10","hdr","off|on",true);
        var scale=Group(body,T("Upscaling and latency","Ampliação e latência"));
        Select(scale,T("Upscaler","Método de ampliação"),"upscaler","dlss|fsr|xess|off",true);
        Select(scale,T("Upscaling mode","Modo de ampliação"),"upscaler_mode","native|ultra quality|quality|balanced|performance|ultra performance",true);
        Select(scale,T("Frame generator","Gerador de fotogramas"),"frame_generator","dlss|fsr|xess",true);
        Select(scale,T("Frame generation","Geração de fotogramas"),"frame_generation","off|2x|3x|4x",true,T("Use 2× with FSR or XeSS on NVIDIA.","Usa 2× com FSR ou XeSS em placas NVIDIA."));
        Select(scale,"NVIDIA Reflex","reflex","off|on|boost",true);
        Select(scale,T("DLSS preset","Modelo DLSS"),"dlssPreset","default|K|M");
        Select(scale,T("Sharpening","Nitidez"),"upscaler_sharpening","off|0.1|0.2|0.3|0.4|0.5|0.6|0.7|0.8|0.9|1",true);
        var world=Group(body,T("World and effects","Mundo e efeitos"));
        Select(world,T("Texture detail","Detalhe das texturas"),"texture_detail","full|1 level down|2 levels down",true);
        Select(world,T("Draw distance","Distância de detalhe"),"draw_scale","20%|30%|40%|50%|60%|70%|80%|90%|100%|125%|150%",true);
        const string density="0%|10%|25%|40%|50%|65%|75%|85%|100%|125%|150%";
        Select(world,T("Pedestrian density","Densidade de peões"),"crowd_density",density,true);
        Select(world,T("Traffic density","Densidade do trânsito"),"traffic_density",density,true);
        Select(world,T("Motion blur","Desfoque de movimento"),"motion_blur","off|on",true);
        Select(world,T("Depth of field","Profundidade de campo"),"depth_of_field","off|on",true);
        Select(world,T("Heat haze","Distorção de calor"),"heat_haze","off|on",true);
        var gpu=Group(body,T("Caldas optimizations","Otimizações Caldas"));
        Switch(gpu,T("Reuse texture memory","Reutilizar memória de texturas"),"gaps",T("Place textures in compatible free space before allocating new blocks.","Usa espaço livre compatível antes de pedir mais blocos à placa gráfica."));
        Switch(gpu,T("Per-thread cache","Cache por thread"),"tls",T("Reuse recent texture size and alignment queries.","Reutiliza consultas recentes de tamanho e alinhamento."));
        Select(gpu,T("Rendering workers","Threads de renderização"),"subrenderWorkers","5|6|7|8");
        Switch(gpu,T("Lazy pipeline compilation","Compilação a pedido"),"lazyPipelines",T("Shorter startup may cause stutter in new areas.","O arranque mais rápido pode causar pausas ao visitar novas zonas."));
    }
    bool Ask(string text)=>MessageBox.Show(this,text,"Caldas",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    static void Open(string path)=>Process.Start(new ProcessStartInfo("explorer.exe"){UseShellExecute=false,ArgumentList={path}});
    void ModsPage(StackPanel body) {
        var g=Group(body,T("Native plugins","Plugins nativos"));
        Switch(g,T("Load mods on launch","Carregar mods ao arrancar"),"mods",T("Only enable trusted DLL and ASI files. New imports start disabled.","Ativa apenas DLL e ASI de confiança. Novos ficheiros ficam desativados."));
        var import=ActionBtn(T("Import mod","Importar mod"),"\uE710",()=>{
            var d=new OpenFileDialog{Filter="DLL, ASI|*.dll;*.asi",CheckFileExists=true};
            if(d.ShowDialog(this)==true){p.Install(d.FileName);Go(2);Toast(T("Imported and disabled","Importado e desativado"));}
        },true);
        var open=ActionBtn(T("Open folder","Abrir pasta"),"\uE8B7",()=>Open(p.Mods));
        Row(g,T("Mod library","Biblioteca de mods"),Line(open,Gap(9),import),p.Mods);
        var files=p.Plugins();var list=Group(body,T("Installed","Instalados")+"   /   "+files.Length);
        if(files.Length==0)Row(list,T("No mods installed","Sem mods instalados"),IconText("\uECAA",24,Dim),T("Import a plugin above. F5 refreshes this list.","Importa um plugin acima. F5 atualiza a lista."));
        foreach(var f in files) {
            var off=Profile.Disabled(f);var name=IOPath.GetFileName(off?f[..^4]:f);
            var sw=new CheckBox{IsChecked=!off};Label(sw,name);
            sw.Click+=(_,_)=>Safe(()=>{
                if(off&&!Ask(T("Allow this plugin to run when mods are enabled?","Permitir a execução deste plugin quando os mods estiverem ativos?")+"\n"+name)){sw.IsChecked=false;return;}
                p.ToggleMod(f);Toast(T("Plugin selection saved","Seleção guardada"));Go(2);
            });
            Row(list,name,sw,((new FileInfo(f).Length+1023)/1024)+" KiB");
        }
    }
    DateTime? LastSave() {
        string path=IOPath.Combine(p.Title,"saves");
        if(!Directory.Exists(path))return null;
        return Directory.EnumerateFiles(path,"manifest",new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint})
            .Where(x=>x.Contains("\\SARC",StringComparison.OrdinalIgnoreCase)).Select(x=>(DateTime?)File.GetLastWriteTime(x)).Max();
    }
    void SavesPage(StackPanel body) {
        var group=Group(body,T("Active profile","Perfil ativo"));
        var latest=LastSave();
        Row(group,T("Caldas progress","Progresso Caldas"),Line(ActionBtn(T("Open folder","Abrir pasta"),"\uE8B7",()=>Open(p.Title)),Gap(8),
            ActionBtn(T("Back up now","Criar cópia"),"\uE74E",()=>{p.Backup("manual");Go(3);Toast(T("Backup created","Cópia guardada"));},true)),
            latest.HasValue?T("Last save  ·  ","Último save  ·  ")+latest.Value.ToString("dd/MM/yyyy  HH:mm"):T("No game save found","Nenhum save encontrado"));
        Switch(group,T("Automatic backup","Cópia automática"),"autoBackup",T("Keep a snapshot before each game session.","Guarda uma cópia antes de cada sessão."));
        Row(group,T("Original VODKA profile","Perfil VODKA original"),ActionBtn(T("Import saves","Importar saves"),"\uE8B5",()=>Restore(p.Original)),
            T("Import a fresh copy without changing the original files.","Importa uma cópia nova sem alterar os ficheiros originais."));
        var copies=p.Backups();var list=Group(body,T("Backup history","Histórico de cópias")+"   /   "+copies.Length);
        Row(list,T("Local backups","Cópias locais"),ActionBtn(T("Open folder","Abrir pasta"),"\uE8B7",()=>Open(p.Snapshots)),p.Snapshots);
        foreach(var file in copies) {
            var path=file;
            var kind=file.EndsWith("_manual")?T("Manual backup","Cópia manual"):file.EndsWith("_auto")?T("Before launch","Antes de jogar"):T("Before restore","Antes da reposição");
            Row(list,Directory.GetLastWriteTime(path).ToString("dd/MM/yyyy   HH:mm:ss"),ActionBtn(T("Restore","Repor"),"\uE777",()=>Restore(path)),kind);
        }
    }
    void Restore(string path) {
        if(!Ask(T("Replace Caldas progress with this copy? Your current progress will be backed up first. Graphics stay unchanged.","Substituir o progresso do Caldas por esta cópia? O progresso atual ficará guardado. Os gráficos mantêm-se.")))return;
        p.Restore(path);Go(3);Toast(T("Progress restored","Progresso reposto"));
    }
    void SettingsPage(StackPanel body) {
        var group=Group(body,T("Launcher","Lançador"));
        Select(group,T("Language","Idioma"),"lang","en|pt",false,T("Changes the launcher only.","Altera apenas o idioma do lançador."));
        Switch(group,T("Minimize while playing","Minimizar durante o jogo"),"autoMinimize");
        Switch(group,T("Skip intro videos","Saltar vídeos de introdução"),"skipIntro");
        Switch(group,T("Performance overlay","Painel de desempenho"),"perfOverlay",T("Press F9 in the game to change the view.","Usa F9 no jogo para alterar a vista."));
        var locations=Group(body,T("Installation","Instalação"));
        void Location(string title,string key,string filename) {
            Row(locations,title,ActionBtn(T("Browse","Escolher"),"\uE8B7",()=>{
                var picker=new OpenFolderDialog{Title=title};
                if(Directory.Exists(p.Get(key)))picker.InitialDirectory=p.Get(key);
                if(picker.ShowDialog(this)!=true)return;
                if(!File.Exists(IOPath.Combine(picker.FolderName,filename)))throw new IOException(T("The folder must contain ","A pasta deve conter ")+filename);
                p.Set(key,picker.FolderName);Go(4);
            }),p.Get(key)==""?T("Choose a folder","Seleciona uma pasta"):p.Get(key));
        }
        Location(T("Game folder","Pasta do jogo"),"game","game_scarlett_master.exe");
        Location(T("VODKA runtime libraries","Bibliotecas VODKA"),"lib",@"D3D12\D3D12Core.dll");
        var issues=p.Problems();
        Row(locations,T("Installation check","Verificação da instalação"),ActionBtn(T("Verify","Verificar"),"\uE9D5",()=>Launch(true)),
            issues.Length>0?string.Join("  ·  ",issues):T("Checks module loading without starting the game.","Verifica o carregamento de módulos sem iniciar o jogo."));
        var tools=Group(body,T("Diagnostics","Diagnóstico"));
        Row(tools,T("Session logs","Registos das sessões"),ActionBtn(T("Open logs","Abrir registos"),"\uE838",()=>Open(p.Logs)),p.Logs);
        Row(tools,T("Caldas profile","Perfil Caldas"),ActionBtn(T("Open folder","Abrir pasta"),"\uE8B7",()=>Open(p.Root)),p.Root);
    }
    async void Launch(bool verify) {
        if(working||test)return;
        var issues=p.Problems();
        if(issues.Length>0){Go(4);MessageBox.Show(this,string.Join("\n",issues),T("Check your setup","Verifica a configuração"));return;}
        if(Process.GetProcessesByName("vodka").Length!=0){Toast(T("Close the game first","Fecha primeiro o jogo"));return;}
        working=true;toastTimer.Stop();page.IsEnabled=false;
        Footer(verify?T("Checking modules…","A verificar módulos…"):T("Playing  ·  Close the game to edit this profile","A jogar  ·  Fecha o jogo para editar o perfil"));
        try {
            if(!verify&&p.On("autoMinimize"))WindowState=WindowState.Minimized;
            await Task.Run(()=>p.Run(verify));
            if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
            working=false;Go(current);Toast(verify?T("Module check passed","Módulos verificados"):T("Session ended","Sessão terminada"));
        } catch(Exception ex) {
            WindowState=WindowState.Normal;
            MessageBox.Show(this,ex.Message,"Caldas",MessageBoxButton.OK,MessageBoxImage.Warning);
        } finally {working=false;page.IsEnabled=true;if(!toastTimer.IsEnabled)Footer();}
    }
}
