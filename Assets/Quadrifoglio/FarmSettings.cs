using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Quadrifoglio
{
    internal sealed class FarmSettings
    {
        const string PreferencesKey = "Quadrifoglio.Settings";
        const string LegacyMotionKey = "Quadrifoglio.CameraMotion";

        [Serializable]
        internal sealed class Preferences
        {
            public bool russian, invertY, cameraMotion = true, autoAdvance = true, vsync = true;
            public float volume = 1, sensitivity = 1, vibration = .75f;
            public int fieldOfView = 67, frameLimit = 0, displayMode, renderHeight;
            public int[] bindings;
        }

        internal readonly Preferences Values = new();
        internal readonly FarmControls Controls;
#if !UNITY_EDITOR
        readonly FullScreenMode launchMode = Screen.fullScreenMode;
        readonly int launchWidth = Screen.width, launchHeight = Screen.height;
#endif
        Gamepad rumbling;
        float pulseUntil;

        internal FarmSettings()
        {
            Values.cameraMotion=PlayerPrefs.GetInt(LegacyMotionKey,1)!=0;
            Values.vsync=QualitySettings.vSyncCount>0;
            string saved=PlayerPrefs.GetString(PreferencesKey);
            if (!string.IsNullOrEmpty(saved))
            {
                try { JsonUtility.FromJsonOverwrite(saved,Values); }
                catch (ArgumentException) { }
            }

            Values.volume=Mathf.Clamp01(Values.volume);
            Values.vibration=Mathf.Clamp01(Values.vibration);
            Values.sensitivity=Mathf.Clamp(Values.sensitivity,.3f,3f);
            Values.fieldOfView=Mathf.Clamp(Values.fieldOfView,55,95);
            Controls=new FarmControls(Values.bindings);
        }

        internal void Save()
        {
            Values.bindings=Controls.Copy();
            PlayerPrefs.SetString(PreferencesKey,JsonUtility.ToJson(Values));
            PlayerPrefs.Save();
        }

        internal void ApplyAudio() => AudioListener.volume=Values.volume;

        internal void ApplyFrameRate()
        {
            QualitySettings.vSyncCount=Values.vsync?1:0;
            Application.targetFrameRate=Values.frameLimit>0?Values.frameLimit:-1;
        }

        internal void ApplyWindow(bool restore=false)
        {
#if !UNITY_EDITOR
            var display=Screen.currentResolution;
            FullScreenMode mode=Values.displayMode==1?FullScreenMode.Windowed:FullScreenMode.FullScreenWindow;
            if (Values.displayMode==0) mode=launchMode;
            if (Values.displayMode==0 && Values.renderHeight==0)
            {
                if (restore) Screen.SetResolution(launchWidth,launchHeight,launchMode);
                return;
            }
            int height=Values.renderHeight>0?Mathf.Min(Values.renderHeight,display.height):display.height;
            int width=Values.renderHeight>0?Mathf.Min(Mathf.RoundToInt(height*16f/9f),display.width):display.width;
            Screen.SetResolution(width,height,mode);
#endif
        }

        internal void Pulse(float low,float high,float seconds)
        {
            var device=Gamepad.current;
            if (device==null || Values.vibration<=0) return;
            if (rumbling!=null && rumbling!=device) StopVibration();
            rumbling=device;
            pulseUntil=Time.unscaledTime+seconds;
            device.SetMotorSpeeds(low*Values.vibration,high*Values.vibration);
        }

        internal void TickVibration()
        {
            if (rumbling!=null && (!rumbling.added || Time.unscaledTime>=pulseUntil)) StopVibration();
        }

        internal void StopVibration()
        {
            if (rumbling==null) return;
            if (rumbling.added) rumbling.ResetHaptics();
            rumbling=null;
        }
    }
}
