using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.IO;
using System.Linq;
using System.Collections.Generic;

class Manager {
    static bool Chinese=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="zh";
    internal static string T(string en,string zh){return Chinese?zh:en;}
    const string ns=" xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' ";
    static FrameworkElement Parse(string s){return (FrameworkElement)XamlReader.Parse(s.Replace(" NS ",ns));}
    Window win;
    StackPanel rows;
    TextBlock status;
    List<WebApp> apps;
    static void Label(FrameworkElement el,string name){AutomationProperties.SetName(el,name);el.ToolTip=name;}
    const string window=@"<Window NS Title='Trayify' Width='780' MinWidth='700' Height='432' MinHeight='340' Background='#F5F7FB' FontFamily='Segoe UI, Microsoft YaHei UI' Foreground='#172644' FontSize='14' WindowStartupLocation='CenterScreen'>
    <Window.Resources>
      <Style TargetType='Button'>
        <Setter Property='Cursor' Value='Hand'/><Setter Property='Padding' Value='16,8'/>
        <Setter Property='Background' Value='White'/><Setter Property='BorderBrush' Value='#D6DEEA'/>
        <Setter Property='Foreground' Value='#24466D'/>
        <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
          <Border x:Name='box' Background='{TemplateBinding Background}' CornerRadius='7' Padding='{TemplateBinding Padding}' BorderThickness='1' BorderBrush='{TemplateBinding BorderBrush}'>
          <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
          <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#316BD8'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='box' Property='Opacity' Value='0.65'/></Trigger></ControlTemplate.Triggers>
        </ControlTemplate></Setter.Value></Setter>
      </Style>
      <Style TargetType='ToggleButton'>
        <Setter Property='Cursor' Value='Hand'/><Setter Property='HorizontalAlignment' Value='Center'/>
        <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToggleButton'>
          <Border x:Name='track' Width='42' Height='24' CornerRadius='12' Background='#9BA9BE' Padding='3'>
            <Ellipse x:Name='knob' Width='18' Height='18' Fill='White' HorizontalAlignment='Left'/>
          </Border><ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'><Setter TargetName='track' Property='Background' Value='#136D61'/><Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='track' Property='Opacity' Value='0.35'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate></Setter.Value></Setter>
      </Style>
    </Window.Resources>
    <DockPanel Margin='26,22'>
      <DockPanel DockPanel.Dock='Top' Margin='0,0,0,22'>
        <Button Name='Refresh' DockPanel.Dock='Right' VerticalAlignment='Center'/>
        <Button Name='Add' DockPanel.Dock='Right' Margin='0,0,10,0' VerticalAlignment='Center' Background='#144F53' BorderBrush='#144F53' Foreground='White'/>
        <StackPanel><TextBlock Text='Trayify' FontSize='29' FontWeight='Bold'/><TextBlock Name='Summary' Margin='0,4,0,0' Foreground='#536781'/></StackPanel>
      </DockPanel>
      <TextBlock Name='Hint' DockPanel.Dock='Bottom' Margin='0,14,0,0' Foreground='#536781' FontSize='13' TextWrapping='Wrap'/>
      <Grid DockPanel.Dock='Top' Margin='18,0,18,9' TextBlock.Foreground='#536781' TextBlock.FontSize='13'>
        <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='110'/><ColumnDefinition Width='110'/><ColumnDefinition Width='100'/></Grid.ColumnDefinitions>
        <TextBlock Name='Apps'/><TextBlock Name='Tray' Grid.Column='1' HorizontalAlignment='Center'/><TextBlock Name='Login' Grid.Column='2' HorizontalAlignment='Center'/>
      </Grid>
      <ScrollViewer VerticalScrollBarVisibility='Auto'><StackPanel Name='Rows'/></ScrollViewer>
    </DockPanel></Window>";
    const string row=@"<Border NS Background='White' BorderBrush='#DFE5EE' BorderThickness='1' Padding='17,16' Margin='0,0,0,9' CornerRadius='11'>
      <Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='110'/><ColumnDefinition Width='110'/><ColumnDefinition Width='100'/></Grid.ColumnDefinitions>
        <DockPanel><Image Name='Logo' Width='36' Height='36' Margin='0,0,13,0'/>
          <StackPanel VerticalAlignment='Center'><TextBlock Name='App' FontWeight='SemiBold' FontSize='15' TextTrimming='CharacterEllipsis'/>
          <TextBlock Name='Detail' Foreground='#586D86' FontSize='12' Margin='0,4,0,0' TextTrimming='CharacterEllipsis'/></StackPanel>
        </DockPanel>
        <ToggleButton Name='On' Grid.Column='1'/><ToggleButton Name='Auto' Grid.Column='2'/>
        <Button Name='Open' Grid.Column='3' VerticalAlignment='Center' HorizontalAlignment='Right'/>
      </Grid></Border>";
    void Guard(Action action){
        try {action();}catch(Exception e){MessageBox.Show(win,e.Message,"Trayify",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    public void Run(){
        win=(Window)Parse(window);
        rows=(StackPanel)win.FindName("Rows");
        status=(TextBlock)win.FindName("Summary");
        var refresh=(Button)win.FindName("Refresh");
        refresh.Content=T("Refresh","刷新");
        refresh.Click+=delegate{Guard(Refresh);};
        var add=(Button)win.FindName("Add");
        add.Content=T("+ Add shortcut","＋ 添加快捷方式");
        add.Click+=delegate{Guard(Import);};
        ((TextBlock)win.FindName("Apps")).Text=T("Edge web apps","Edge 网页应用");
        ((TextBlock)win.FindName("Tray")).Text=T("Close to tray","关闭到托盘");
        ((TextBlock)win.FindName("Login")).Text=T("Start at login","开机自启");
        ((TextBlock)win.FindName("Hint")).Text=T("Use Open to start with Trayify. Closing this window keeps your tray apps running.","通过「打开」启动托管应用。关闭管理窗口后，已启动的托盘应用会继续运行。");
        win.Loaded+=delegate{Guard(Refresh);};
        new Application().Run(win);
    }
    void Import(){
        var dialog=new Microsoft.Win32.OpenFileDialog{Filter="Edge (*.lnk)|*.lnk",DereferenceLinks=false};
        if(dialog.ShowDialog(win)!=true)return;
        var app=WebApp.Import(dialog.FileName);
        if(app.Enabled)throw new Exception(T("Already managed.","该应用已启用托盘。"));
        Enable(app);
        Refresh();
    }
    void Enable(WebApp app){
        if(apps.Any(a=>a.Enabled && a.Key!=app.Key && a.Title==app.Title))
            throw new Exception(T("Another managed app has this window title.","已有同名窗口，请使用唯一的应用名称。"));
        app.Enable();
        try{app.Start();}catch{app.Disable();throw;}
    }
    void Refresh(){
        apps=WebApp.Scan();
        rows.Children.Clear();
        status.Text=string.Format(T("{0} detected   ·   {1} managed","发现 {0} 个应用   ·   已托管 {1} 个"),apps.Count,apps.Count(a=>a.Enabled));
        if(apps.Count==0)rows.Children.Add(new TextBlock{Text=T("Install a site as an app in Edge, then refresh or add its shortcut.","先在 Edge 中将网站安装为应用，再刷新列表或添加快捷方式。"),Margin=new Thickness(12,32,0,0),TextWrapping=TextWrapping.Wrap});
        foreach(var a in apps){
            var card=Parse(row);
            var on=(ToggleButton)card.FindName("On");
            var auto=(ToggleButton)card.FindName("Auto");
            var open=(Button)card.FindName("Open");
            ((TextBlock)card.FindName("App")).Text=a.Name;
            var detail=(TextBlock)card.FindName("Detail");
            Action update=delegate{detail.Text=a.Profile+"   ·   "+(!a.Enabled?T("Not managed","未托管"):a.Running?T("Running","运行中"):T("Ready","已配置"));};
            update();
            var poll=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
            poll.Tick+=delegate{update();};
            card.Unloaded+=delegate{poll.Stop();};
            poll.Start();
            card.ToolTip=a.Title;
            try{
                using(var ico=new System.Drawing.Icon(a.IconPath,40,40))
                    ((Image)card.FindName("Logo")).Source=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(ico.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            }catch(Exception){}
            open.Content=T("Open","打开");
            on.IsChecked=a.Enabled;
            auto.IsChecked=a.Auto;
            auto.IsEnabled=a.Enabled;
            Label(on,T("Close to tray","关闭到托盘")+" · "+a.Name);
            Label(auto,T("Start at login","开机自启")+" · "+a.Name);
            RoutedEventHandler changeTray=delegate{Guard(delegate{if(on.IsChecked==true)Enable(a);else a.Disable();});Guard(Refresh);};
            on.Checked+=changeTray; on.Unchecked+=changeTray;
            RoutedEventHandler changeLogin=delegate{Guard(delegate{a.Login(auto.IsChecked==true);});Guard(Refresh);};
            auto.Checked+=changeLogin; auto.Unchecked+=changeLogin;
            open.Click+=delegate{Guard(a.Start);};
            rows.Children.Add(card);
        }
    }
}
