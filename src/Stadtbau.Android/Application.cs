using Android.Runtime;

namespace Stadtbau.Android;

/// <summary>
/// S 0.84.0 (Teil T7): Application des Werkzeugs ohne das alte Fenster (bis S 0.83.0 AvaloniaAndroidApplication). Name und Namensraum
/// bleiben, sonst aendert sich der Java-Name crc64bf3dfbb94ba4d85e.Application, von dem AnsichtApp.java erbt (Godot.targets prueft ihn).
/// </summary>
[global::Android.App.Application]
public class Application : global::Android.App.Application
{
    protected Application(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
    {
    }
}
