using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void LearningLabTest(MainWindow w,string folder,Action<string> log)
    {
        int count=0;
        void Check(bool ok,string message){if(!ok)throw new Exception(message);log($"PASS {++count:00}: {message}");}
        void Settle()=>Pump(Task.Delay(180));
        T FindControl<T>(Window host,string name) where T:Control=>host.GetVisualDescendants().OfType<T>().First(c=>c.Name==name);
        void Click(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Settle();}
        void Shot(Window host,string name){Settle();Snap(host,Path.Combine(folder,name+".png"));}
        var book=w.BookModel.ToJson();var terrain=w.DecorModel.ToJson();int journal=w.JournalCount;
        w.TestKey(Avalonia.Input.Key.F1,KeyModifiers.Control);Settle();
        Check(w.GuideWindow!=null,"Contextual guide opens");
        Shot(w.GuideWindow,"01-guide-reference");
        Click(FindControl<Button>(w.GuideWindow,"GuideHome"));
        var dashboard=FindControl<Avalonia.Controls.Primitives.UniformGrid>(w.GuideWindow,"GuideCards");
        Check(dashboard.Children.Count==14,"Visual home contains fourteen task cards");
        var previews=dashboard.GetVisualDescendants().OfType<Image>().Where(i=>i.Name?.StartsWith("GuideScreenshot")==true).ToArray();
        Check(previews.Length==14&&previews.All(i=>i.Source is Avalonia.Media.Imaging.Bitmap)&&previews.Select(i=>i.Source).Distinct().Count()==14,"All fourteen cards render real bitmap screenshots");
        Check(w.GuideWindow.GetVisualDescendants().OfType<Expander>().All(e=>!e.IsExpanded),"Detailed chapters are collapsed on home");
        Shot(w.GuideWindow,"01-guide-home");
        w.GuideWindow.Width=640;w.GuideWindow.Height=480;Settle();w.GuideWindow.UpdateLayout();Settle();
        Check(dashboard.Columns==1,"Cards stack on small screens");Shot(w.GuideWindow,"01-guide-home-compact");
        w.GuideWindow.Width=1100;w.GuideWindow.Height=760;Settle();
        Click(FindControl<Button>(w.GuideWindow,"GuideCardPaint"));
        var lab=w.LearningLabWindow;
        Check(lab!=null&&lab.IsVisible,"Paint card opens its real walkthrough picker");
        var choice=FindControl<ComboBox>(lab,"LabChoice");
        Check(choice.SelectedIndex==2,"Paint is preselected");
        for(int i=0;i<choice.ItemCount;i++)
        {
            choice.SelectedIndex=i;Settle();
            Check(FindControl<Button>(lab,"LabLive").IsEnabled,"Workflow "+choice.SelectedItem+" offers real editor actions");
        }
        choice.SelectedIndex=2;Settle();Shot(lab,"lab-Paint");
        Click(FindControl<Button>(lab,"LabShowScreenshot"));
        Check(w.GuideScreenshotWindow?.IsVisible==true&&FindControl<Image>(w.GuideScreenshotWindow,"FullGuideScreenshot").Source is Avalonia.Media.Imaging.Bitmap,"The walkthrough opens a larger actual screenshot");
        Shot(w.GuideScreenshotWindow,"guide-full-screenshot");w.GuideScreenshotWindow.Close();Settle();
        choice.SelectedIndex=1;Settle();Click(FindControl<Button>(lab,"LabLive"));Pump(w.WalkthroughAction);Settle();
        Check(w.LearningLabWindow==null&&w.GuideWindow==null&&FindControl<TextBlock>(w,"FirstEditHint")!=null,"Stamp walkthrough uses actual map guide, not a quiz");
        Shot(w,"lab-live-stamp");
        var finish=w.GetVisualDescendants().OfType<Button>().First(b=>b.Content?.ToString()=="End guide"||b.Content?.ToString()=="Finish");
        Click(finish);
        w.TestKey(Avalonia.Input.Key.F1,KeyModifiers.Control);Settle();Click(FindControl<Button>(w.GuideWindow,"GuideHome"));
        Click(FindControl<Button>(w.GuideWindow,"GuideCardWorld"));
        lab=w.LearningLabWindow;Click(FindControl<Button>(lab,"LabLive"));Pump(w.WalkthroughAction);Settle();
        Check(w.LearningCoachWindow?.IsVisible==true&&w._overview!=null,"World opens actual overview and the step-by-step coach");
        var coach=w.LearningCoachWindow;Shot(coach,"lab-world-coach");
        Click(FindControl<Button>(coach,"CoachNext"));
        Check(FindControl<TextBlock>(coach,"CoachProgress").Text.Contains("ACTION 2"),"Coach advances through real instructions");
        coach.Close();w.ShowEditor();
        Check(w.BookModel.ToJson()==book&&w.DecorModel.ToJson()==terrain&&w.JournalCount==journal,"Browsing and starting walkthroughs leave project data and undo history unchanged");
        w.Width=1600;w.Height=900;Settle();w.FitMap();
        Shot(w,"02-stamp");
        Click(w.EventMode);Pump(w.WorkspaceSwitch);Settle();Shot(w,"03-place-events");
        Click(w.StampMode);Pump(w.WorkspaceSwitch);
        if(w.EmptyProject)
        {
            Click(w.PaintMode);Pump(w.WorkspaceSwitch);Shot(w,"04-paint");
            Click(w.BuildMode);Pump(w.WorkspaceSwitch);Shot(w,"05-build");
            Click(w.GenerateMode);Pump(w.WorkspaceSwitch);Shot(w,"06-generate");
            if(w.GeneratorButtons.TryGetValue("Terrain",out var terrainButton)){
                Click(terrainButton);if(w.Shapes!=null){Pump(w.Shapes.Pending);Shot(w,"07-terrain-preview");w.FinishGenerator(false);Settle();}
            }
            Click(w.StampMode);Pump(w.WorkspaceSwitch);
        }
        else
        {
            Click(w.DungeonTab);Pump(w.DungeonOverviewAction);Pump(w.DungeonOverviewDraw);Shot(w,"08-dungeon-overview");
            w.ShowEditor();
        }
        w.ShowOverview();if(w._overview!=null)Pump(w._overview.Pending);Shot(w,"09-world-overview");w.ShowEditor();
        w.ShowCampaign();Shot(w,"10-campaign");w.ShowEditor();
        w.TestDatabaseWindow=db=>{
            db.Width=1450;db.Height=850;db.Show();Settle();
            foreach(var c in new[]{"Enemies","Bosses","People","Traps","Items","Drops","Shops","Dungeons","Places","Game start","Music","Sounds","HUD","Menus & title","Texts","Link"})
            {
                db.ShowCategory(c);Settle();Shot(db,"db-"+c.Replace(' ','-').Replace("&","and"));
            }
            db.Close();
        };
        try{Pump(w.EditDatabase());}finally{w.TestDatabaseWindow=null;}
        log("Learning lab gallery complete");
    }
}
