using UnityEngine;
using UnityEngine.InputSystem;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        enum SettingsPage { General, Display, Controls }
        const int BindingsPerPage = 10;
        static readonly int[] frameLimits = {0,30,60,90,120,144,165,240};
        static readonly int[] screenHeights = {0,720,900,1080,1440,2160};

        SettingsPage settingsPage;
        int bindingPage, captureFrame;
        FarmAction? bindingAction;
        string bindingNotice;

        internal bool CancelBinding()
        {
            if (!bindingAction.HasValue) return false;
            bindingAction=null;
            bindingNotice=null;
            return true;
        }

        bool UpdateSettingsBinding()
        {
            if (game.ScreenMode!=FieldSession.View.Settings)
            {
                CancelBinding();
                return false;
            }
            if (bindingAction is not FarmAction action) return false;
            if (Mouse.current is Mouse mouse && mouse.leftButton.wasPressedThisFrame)
            {
                var position=mouse.position.ReadValue();
                var point=new Vector2(position.x,Screen.height-position.y)/Scale;
                if (SettingsBackRect.Contains(point))
                {
                    CancelBinding();
                    return true;
                }
            }
            if (Time.frameCount>captureFrame && Keyboard.current?.escapeKey.wasPressedThisFrame!=true &&
                FarmControls.ReadNewBinding(out int button))
            {
                var swapped=game.Controls.Swap(action,button);
                game.Settings.Save();
                bindingAction=null;
                bindingNotice=swapped is FarmAction other
                    ? string.Format(Local("Bindings swapped with «{0}»."),Local(FarmControls.Actions[(int)other].Label))
                    : Local("Binding saved.");
            }
            return true;
        }

        void SettingsPanel()
        {
            const float w=864,h=464;
            float x=(width-w)*.5f,y=(height-h)*.5f;
            LinenCard(new Rect(x,y,w,h),12);
            LinenText(new Rect(x+25,y+13,500,48),"Settings",28,oliveInk,true);
            SettingsTab(x+25,y+68,SettingsPage.General,"General");
            SettingsTab(x+185,y+68,SettingsPage.Display,"Display");
            SettingsTab(x+345,y+68,SettingsPage.Controls,"Controls");
            Fill(x+25,y+112,w-50,1,rule);

            switch (settingsPage)
            {
                case SettingsPage.General: GeneralSettings(x+25,y+126); break;
                case SettingsPage.Display: DisplaySettings(x+25,y+126); break;
                case SettingsPage.Controls: BindingSettings(x+25,y+126); break;
            }

            Fill(x+25,y+407,w-50,1,rule);
            bool idle=!bindingAction.HasValue;
            if (LinenButton(new Rect(x+25,y+421,199,30),"Restore defaults",idle,quiet:true)) RestoreSettings();
            if (LinenButton(SettingsBackRect,idle?"Back":"Cancel",true))
            {
                if (!CancelBinding()) game.SetView(FieldSession.View.Pause);
            }
        }

        Rect SettingsBackRect => new(width*.5f+279,height*.5f+189,128,30);

        void SettingsTab(float x,float y,SettingsPage page,string label)
        {
            bool selected=settingsPage==page;
            var rect=new Rect(x,y,148,33);
            Rounded(rect,selected?olive:rect.Contains(pointer)?oliveWash:linen,5);
            LinenText(rect,label,17,selected?linen:oliveInk,true,TextAnchor.MiddleCenter);
            if (!bindingAction.HasValue && TakeClick(rect))
            {
                settingsPage=page;
                bindingNotice=null;
            }
        }

        void GeneralSettings(float x,float y)
        {
            var settings=game.Settings;
            var values=settings.Values;
            int change=Setting(x,y,"Language",values.russian?"Русский":"English");
            if (change!=0) { values.russian=!values.russian;settings.Save(); }

            change=Setting(x,y+57,"Master volume",Percent(values.volume),values.volume>0,values.volume<1);
            if (change!=0)
            {
                values.volume=Mathf.Clamp01(Mathf.Round((values.volume+change*.1f)*10)*.1f);
                settings.ApplyAudio();
                settings.Save();
            }

            change=Setting(x,y+114,"Mouse sensitivity",$"{values.sensitivity:0.0}×",values.sensitivity>.31f,values.sensitivity<2.99f);
            if (change!=0)
            {
                values.sensitivity=Mathf.Clamp(Mathf.Round((values.sensitivity+change*.1f)*10)*.1f,.3f,3f);
                settings.Save();
            }

            change=Setting(x,y+171,"Vertical mouse look",values.invertY?"Inverted":"Normal");
            if (change!=0) { values.invertY=!values.invertY;settings.Save(); }

            float right=x+414;
            change=Setting(right,y,"Camera motion",values.cameraMotion?"Subtle":"Off");
            if (change!=0) { values.cameraMotion=!values.cameraMotion;settings.Save(); }

            change=Setting(right,y+57,"Field of view",$"{values.fieldOfView}°",values.fieldOfView>55,values.fieldOfView<95);
            if (change!=0)
            {
                values.fieldOfView=Mathf.Clamp(values.fieldOfView+change*5,55,95);
                settings.Save();
            }

            change=Setting(right,y+114,"Automatic subtitles",values.autoAdvance?"On":"Off");
            if (change!=0) game.SetAutoAdvance(!values.autoAdvance);

            change=Setting(right,y+171,"Controller vibration",Percent(values.vibration),values.vibration>0,values.vibration<1);
            if (change!=0)
            {
                values.vibration=Mathf.Clamp01(values.vibration+change*.25f);
                settings.StopVibration();
                settings.Save();
            }
            bool connected=Gamepad.current!=null;
            if (LinenButton(new Rect(right,y+232,183,29),"Test vibration",connected && values.vibration>0,quiet:true))
                settings.Pulse(.70f,.85f,.35f);
            LinenText(new Rect(right+196,y+232,204,29),connected?"Controller connected":"Connect a controller",13,oliveInk);
        }

        void DisplaySettings(float x,float y)
        {
            var settings=game.Settings;
            var values=settings.Values;
            const float column=414;
            string mode=values.displayMode switch {1=>"Windowed",2=>"Borderless",_=>"System default"};
            int change=Setting(x,y,"Window mode",mode);
            if (change!=0)
            {
                values.displayMode=(values.displayMode+change+3)%3;
                settings.ApplyWindow(true);
                settings.Save();
            }

            int maxHeight=Screen.currentResolution.height;
            int height=values.renderHeight;
            string resolution=height==0?"Desktop":$"{Mathf.RoundToInt(height*16f/9f)} × {height}";
            change=Setting(x,y+57,"Resolution",resolution);
            if (change!=0)
            {
                int maxIndex=System.Array.FindLastIndex(screenHeights,h=>h<=maxHeight);
                int current=Mathf.Clamp(System.Array.IndexOf(screenHeights,height),0,maxIndex);
                values.renderHeight=screenHeights[(current+change+maxIndex+1)%(maxIndex+1)];
                settings.ApplyWindow(true);
                settings.Save();
            }

            change=Setting(x,y+114,"Clover draw distance",$"{OuterMeadows.DrawDistance} m");
            if (change!=0)
            {
                var distances=OuterMeadows.Distances;
                int current=System.Array.IndexOf(distances,OuterMeadows.DrawDistance);
                OuterMeadows.DrawDistance=distances[(current+change+distances.Length)%distances.Length];
            }

            change=Setting(x+column,y,"Vertical sync",values.vsync?"On":"Off");
            if (change!=0)
            {
                values.vsync=!values.vsync;
                settings.ApplyFrameRate();
                settings.Save();
            }

            int limit=values.frameLimit;
            change=Setting(x+column,y+57,"Frame rate limit",values.vsync?"Display refresh":limit==0?"Unlimited":$"{limit} FPS",
                !values.vsync,!values.vsync);
            if (change!=0)
            {
                int current=Mathf.Max(0,System.Array.IndexOf(frameLimits,limit));
                values.frameLimit=frameLimits[(current+change+frameLimits.Length)%frameLimits.Length];
                settings.ApplyFrameRate();
                settings.Save();
            }
#if UNITY_EDITOR
            LinenText(new Rect(x,y+205,814,35),"Window mode and resolution apply in the standalone game.",14,oliveInk);
#endif
        }

        void BindingSettings(float x,float y)
        {
            int pages=(FarmControls.Actions.Length+BindingsPerPage-1)/BindingsPerPage;
            int from=bindingPage*BindingsPerPage;
            int count=Mathf.Min(BindingsPerPage,FarmControls.Actions.Length-from);
            bool idle=!bindingAction.HasValue;
            for (int i=0;i<count;i++)
            {
                var (action,label,_)=FarmControls.Actions[from+i];
                float left=x+(i/5)*414,top=y+(i%5)*42;
                Rounded(new Rect(left,top,400,36),oliveWash,5);
                LinenText(new Rect(left+10,top+2,274,32),label,14,oliveInk,wrap:true);
                string key=bindingAction==action?"…":game.Controls.Label(action);
                if (LinenButton(new Rect(left+295,top+4,97,28),key,idle,quiet:true))
                {
                    bindingAction=action;
                    captureFrame=Time.frameCount;
                    bindingNotice=null;
                }
            }
            if (LinenButton(new Rect(x+563,y+225,93,29),"Previous",idle && bindingPage>0,quiet:true)) bindingPage--;
            LinenText(new Rect(x+657,y+225,57,29),$"{bindingPage+1} / {pages}",14,oliveInk,false,TextAnchor.MiddleCenter);
            if (LinenButton(new Rect(x+717,y+225,97,29),"Next",idle && bindingPage<pages-1,quiet:true)) bindingPage++;
            string message=idle?bindingNotice??"Esc is reserved for pause and back.": "Press a key or mouse button. Esc cancels.";
            LinenText(new Rect(x,y+219,550,42),message,14,oliveInk,wrap:true);
        }

        int Setting(float x,float y,string label,string value,bool lower=true,bool higher=true)
        {
            LinenText(new Rect(x,y,400,21),label,15,oliveInk,true);
            Rounded(new Rect(x,y+24,400,27),oliveWash,5);
            LinenText(new Rect(x+44,y+24,312,27),value,16,oliveInk,false,TextAnchor.MiddleCenter);
            if (LinenButton(new Rect(x+3,y+26,34,23),"‹",lower,quiet:true)) return -1;
            if (LinenButton(new Rect(x+363,y+26,34,23),"›",higher,quiet:true)) return 1;
            return 0;
        }

        static string Percent(float value) => $"{Mathf.RoundToInt(value*100)}%";

        void RestoreSettings()
        {
            var settings=game.Settings;
            var values=settings.Values;
            var defaults=new FarmSettings.Preferences();
            switch (settingsPage)
            {
                case SettingsPage.General:
                    values.russian=defaults.russian;values.invertY=defaults.invertY;
                    values.cameraMotion=defaults.cameraMotion;values.fieldOfView=defaults.fieldOfView;
                    values.sensitivity=defaults.sensitivity;values.vibration=defaults.vibration;values.volume=defaults.volume;
                    settings.ApplyAudio();
                    settings.StopVibration();
                    game.SetAutoAdvance(defaults.autoAdvance);
                    break;
                case SettingsPage.Display:
                    values.displayMode=0;values.renderHeight=0;values.frameLimit=0;values.vsync=defaults.vsync;
                    OuterMeadows.DrawDistance=60;
                    settings.ApplyWindow(true);
                    settings.ApplyFrameRate();
                    break;
                case SettingsPage.Controls:
                    game.Controls.Reset();
                    bindingNotice=null;
                    break;
            }
            settings.Save();
        }
    }
}
