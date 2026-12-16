using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Content.Res;

namespace DialcronSB;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void AttachBaseContext(Context? @base)
	{
		var configuration = new Configuration(@base?.Resources?.Configuration);
		configuration.FontScale = 1.0f;

		base.AttachBaseContext(@base?.CreateConfigurationContext(configuration) ?? @base);
	}
}
