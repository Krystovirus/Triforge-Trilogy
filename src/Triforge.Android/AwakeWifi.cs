using Android.Content;
using Android.Net.Wifi;

namespace Triforge.Droid;

/// <summary>
/// The Wi-Fi of a game played with the devices around: without a word, a phone lets it sleep between two packets (the others' Links stutter)
/// and does not hear what is said to the whole network (its game is not found). Asked for while such a game is open, looked for or joined only.
/// </summary>
internal static class AwakeWifi
{
    private static WifiManager.MulticastLock s_hears;
    private static WifiManager.WifiLock s_awake;

    public static void Keep(Context context, bool on)
    {
        try
        {
            if (s_awake == null)
            {
                if (!on || context.ApplicationContext!.GetSystemService(Context.WifiService) is not WifiManager wifi)
                    return;
                s_hears = wifi.CreateMulticastLock("Triforge")!;
                s_awake = wifi.CreateWifiLock(System.OperatingSystem.IsAndroidVersionAtLeast(29) ? Android.Net.WifiMode.FullLowLatency : Android.Net.WifiMode.FullHighPerf, "Triforge")!;
                s_hears.SetReferenceCounted(false);
                s_awake.SetReferenceCounted(false);
            }
            if (on)
            {
                s_hears.Acquire();
                s_awake.Acquire();
            }
            else
            {
                s_hears.Release();
                s_awake.Release();
            }
        }
        catch (Java.Lang.Exception ex) { TriforgeApp.Note(ex); }   // (a device without Wi-Fi: its network goes by a cable)
    }
}
