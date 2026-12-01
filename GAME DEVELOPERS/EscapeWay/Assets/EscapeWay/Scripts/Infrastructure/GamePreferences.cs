using UnityEngine;

namespace EscapeWay.Infrastructure
{
    public static class GamePreferences
    {
        public static int MoveInput
        {
            get
            {
                int mode = PlayerPrefs.GetInt("moveInput", 1);
                return mode == 2 && !SystemInfo.supportsAccelerometer ? 1 : mode;
            }
        }
        public static bool Reverse => PlayerPrefs.GetInt("reversePan", 0) != 0;
        public static bool Targets => PlayerPrefs.GetInt("showTargets", 1) != 0;
        public static bool Vibration=>PlayerPrefs.GetInt("vibration",1)!=0;
        public static int Graphics=>Mathf.Clamp(PlayerPrefs.GetInt("graphicsQuality",Mathf.RoundToInt(QualitySettings.GetQualityLevel()*2f/Mathf.Max(1,QualitySettings.names.Length-1))),0,2);
        public static void SetVibration(bool value){PlayerPrefs.SetInt("vibration",value?1:0);PlayerPrefs.Save();}
        public static void SetGraphics(int value)
        {
            PlayerPrefs.SetInt("graphicsQuality",Mathf.Clamp(value,0,2));PlayerPrefs.Save();ApplyGraphics();
        }
        public static void ApplyGraphics()
        {
            if(PlayerPrefs.HasKey("graphicsQuality"))QualitySettings.SetQualityLevel(Mathf.RoundToInt(Graphics*(QualitySettings.names.Length-1)/2f),true);
        }
        public static void Pulse()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(Vibration)Handheld.Vibrate();
#endif
        }
    }
}
