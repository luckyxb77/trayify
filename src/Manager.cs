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
        <Button Name='Hidden' DockPanel.Dock='Right' Margin='0,0,10,0' VerticalAlignment='Center'/>
        <Button Name='Add' DockPanel.Dock='Right' Margin='0,0,10,0' VerticalAlignment='Center' Background='#144F53' BorderBrush='#144F53' Foreground='White'/>
        <StackPanel><TextBlock Text='Trayify' FontSize='29' FontWeight='Bold'/><TextBlock Name='Summary' Margin='0,4,0,0' Foreground='#536781'/></StackPanel>
      </DockPanel>
      <TextBlock Name='Hint' DockPanel.Dock='Bottom' Margin='0,14,0,0' Foreground='#536781' FontSize='13' TextWrapping='Wrap'/>
      <Grid DockPanel.Dock='Top' Margin='18,0,18,9' TextBlock.Foreground='#536781' TextBlock.FontSize='13'>
        <Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='110'/><ColumnDefinition Width='110'/><ColumnDefinition Width='130'/></Grid.ColumnDefinitions>
        <TextBlock Name='Apps'/><TextBlock Name='Tray' Grid.Column='1' HorizontalAlignment='Center'/><TextBlock Name='Login' Grid.Column='2' HorizontalAlignment='Center'/>
      </Grid>
      <ScrollViewer VerticalScrollBarVisibility='Auto'><StackPanel Name='Rows'/></ScrollViewer>
    </DockPanel></Window>";
    const string row=@"<Border NS Background='White' BorderBrush='#DFE5EE' BorderThickness='1' Padding='17,16' Margin='0,0,0,9' CornerRadius='11'>
      <Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='110'/><ColumnDefinition Width='110'/><ColumnDefinition Width='130'/></Grid.ColumnDefinitions>
        <DockPanel><Image Name='Logo' Width='36' Height='36' Margin='0,0,13,0'/>
          <StackPanel VerticalAlignment='Center'><TextBlock Name='App' FontWeight='SemiBold' FontSize='15' TextTrimming='CharacterEllipsis'/>
          <TextBlock Name='Detail' Foreground='#586D86' FontSize='12' Margin='0,4,0,0' TextTrimming='CharacterEllipsis'/></StackPanel>
        </DockPanel>
        <ToggleButton Name='On' Grid.Column='1'/><ToggleButton Name='Auto' Grid.Column='2'/>
        <StackPanel Grid.Column='3' Orientation='Horizontal' VerticalAlignment='Center' HorizontalAlignment='Right'>
          <Button Name='Open'/>
          <Button Name='More' Content='⋯' FontSize='17' Padding='9,4' Margin='8,0,0,0'/>
        </StackPanel>
      </Grid></Border>";
    void Guard(Action action){
        try {action();}catch(Exception e){MessageBox.Show(win,e.Message,"Trayify",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    void RestoreManager(){
        if(!win.IsEnabled){
            foreach(Window child in win.OwnedWindows)if(child.IsVisible)child.Activate();
            return;
        }
        if(!win.IsVisible)win.Show();
        if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
        win.Activate();
        Guard(Refresh);
    }
    public void Run(){
        bool first;
        using(var wake=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,
            @"Local\Trayify.Manager.Show",out first)){
            if(!first){wake.Set();return;}
            RunManager(wake);
        }
    }
    void RunManager(System.Threading.EventWaitHandle wake){
        win=(Window)Parse(window);
        rows=(StackPanel)win.FindName("Rows");
        status=(TextBlock)win.FindName("Summary");
        var refresh=(Button)win.FindName("Refresh");
        var hiddenButton=(Button)win.FindName("Hidden");
        hiddenButton.Click+=delegate{hiddenButton.ContextMenu.IsOpen=true;};
        refresh.Content=T("Refresh","刷新");
        refresh.Click+=delegate{Guard(Refresh);};
        var add=(Button)win.FindName("Add");
        add.Content=T("+ Add shortcut","＋ 添加快捷方式");
        add.Click+=delegate{Guard(Import);};
        ((TextBlock)win.FindName("Apps")).Text=T("Edge web apps","Edge 网页应用");
        ((TextBlock)win.FindName("Tray")).Text=T("Close to tray","关闭到托盘");
        ((TextBlock)win.FindName("Login")).Text=T("Start at login","开机自启");
        ((TextBlock)win.FindName("Hint")).Text=T("Close to hide Trayify. Double-click its tray icon to reopen the manager.","点击 × 收起管理器，双击 Trayify 托盘图标重新打开。");
        win.Loaded+=delegate{Guard(Refresh);};
        var app=new Application();
        bool quitting=false;
        app.SessionEnding+=delegate{quitting=true;};
        win.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
            if(!quitting){e.Cancel=true;win.Hide();rows.Children.Clear();}
        };
        using(var image=System.Drawing.Icon.ExtractAssociatedIcon(WebApp.Exe))
        using(var menu=new System.Windows.Forms.ContextMenuStrip())
        using(var tray=new System.Windows.Forms.NotifyIcon()){
            menu.Items.Add(T("Open Trayify","打开 Trayify"),null,delegate{RestoreManager();});
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add(T("Exit manager","退出管理器"),null,delegate{
                if(!win.IsEnabled){RestoreManager();return;}
                quitting=true;
                app.Shutdown();
            });
            tray.Icon=image;
            tray.Text=T("Trayify manager","Trayify 管理器");
            tray.ContextMenuStrip=menu;
            tray.MouseDoubleClick+=delegate(object sender,System.Windows.Forms.MouseEventArgs e){
                if(e.Button==System.Windows.Forms.MouseButtons.Left)RestoreManager();
            };
            tray.Visible=true;
            var registration=System.Threading.ThreadPool.RegisterWaitForSingleObject(wake,delegate{
                if(!win.Dispatcher.HasShutdownStarted)win.Dispatcher.BeginInvoke(new Action(RestoreManager));
            },null,System.Threading.Timeout.Infinite,false);
            try{app.Run(win);}
            finally{registration.Unregister(null);tray.Visible=false;}
        }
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
    void Rename(WebApp app){
        var dialog=new Window{Title=T("Edit display name","编辑应用名称"),Owner=win,Width=410,
            SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new StackPanel{Margin=new Thickness(20)};
        dialog.Content=panel;
        panel.Children.Add(new TextBlock{Text=T("Only the list name changes. Clear to reset.","仅修改列表名称，留空可恢复原名。")});
        var input=new TextBox{Text=app.DisplayName,MaxLength=80,Padding=new Thickness(7),Margin=new Thickness(0,12,0,16)};
        panel.Children.Add(input);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var save=new Button{Content=T("Save","保存"),Padding=new Thickness(16,5,16,5),IsDefault=true};
        save.Click+=delegate{dialog.DialogResult=true;};
        actions.Children.Add(new Button{Content=T("Cancel","取消"),IsCancel=true,Margin=new Thickness(0,0,10,0),Padding=save.Padding});
        actions.Children.Add(save);
        panel.Children.Add(actions);
        dialog.Loaded+=delegate{input.Focus();input.SelectAll();};
        if(dialog.ShowDialog()==true)app.DisplayName=input.Text;
    }
    void Option(ContextMenu menu,string text,Action action){
        var item=new MenuItem{Header=text};
        item.Click+=delegate{Guard(action);Guard(Refresh);};
        menu.Items.Add(item);
    }
    void Menu(Button button,ContextMenu menu){
        button.ContextMenu=menu;
        menu.PlacementTarget=button;
        menu.Placement=PlacementMode.Bottom;
        button.Click+=delegate{button.ContextMenu.IsOpen=true;};
    }
    void Refresh(){
        var all=WebApp.Scan();
        apps=all.Where(a=>!a.Hidden).ToList();
        var hidden=(Button)win.FindName("Hidden");
        int count=all.Count-apps.Count;
        hidden.Content=T("Hidden","已隐藏")+" ("+count+")";
        hidden.Visibility=count==0?Visibility.Collapsed:Visibility.Visible;
        var restore=new ContextMenu();
        foreach(var a in all.Where(x=>x.Hidden))
            Option(restore,T("Restore ","恢复 ")+a.DisplayName.Replace("_","__")+" · "+a.Profile.Replace("_","__"),a.Restore);
        hidden.ContextMenu=restore;
        restore.PlacementTarget=hidden;
        restore.Placement=PlacementMode.Bottom;
        rows.Children.Clear();
        status.Text=string.Format(T("{0} detected   ·   {1} managed","发现 {0} 个应用   ·   已托管 {1} 个"),apps.Count,apps.Count(a=>a.Enabled));
        if(apps.Count==0)rows.Children.Add(new TextBlock{Text=count>0?T("Use Hidden to restore an app.","点击上方「已隐藏」可恢复应用。"):T("Install a site as an app in Edge, then refresh or add its shortcut.","先在 Edge 中将网站安装为应用，再刷新列表或添加快捷方式。"),Margin=new Thickness(12,32,0,0),TextWrapping=TextWrapping.Wrap});
        foreach(var a in apps){
            var card=Parse(row);
            var on=(ToggleButton)card.FindName("On");
            var auto=(ToggleButton)card.FindName("Auto");
            var open=(Button)card.FindName("Open");
            string display=a.DisplayName;
            ((TextBlock)card.FindName("App")).Text=display;
            var more=(Button)card.FindName("More");
            Label(more,T("More","更多操作")+" · "+display);
            var menu=new ContextMenu();
            Option(menu,T("Edit display name","编辑应用名称"),delegate{Rename(a);});
            if(a.Enabled)Option(menu,T("Stop managing","取消托管"),a.Disable);
            menu.Items.Add(new Separator());
            Option(menu,T("Remove from list","从列表移除"),delegate{
                string prompt=string.Format(T("Remove {0} from the list? This stops tray management and login startup. The Edge app stays installed. Restore it from Hidden.",
                    "从列表移除「{0}」？这会停止托管和自启，保留 Edge 应用。可从「已隐藏」恢复。"),display);
                if(MessageBox.Show(win,prompt,"Trayify",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)a.HideFromList();
            });
            Menu(more,menu);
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
