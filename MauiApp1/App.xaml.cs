using MauiApp1.Views;
using Microsoft.Extensions.DependencyInjection;

namespace MauiApp1;

public partial class App : Application
{
	private readonly IServiceProvider _services;

	public App(IServiceProvider services)
	{
		InitializeComponent();

		// The diary uses a light palette; pin the app theme so default control
		// colours (Entry text, dialogs, …) don't follow the system dark theme.
		UserAppTheme = AppTheme.Light;

		_services = services;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var root = new NavigationPage(_services.GetRequiredService<DashboardPage>())
		{
			BarBackgroundColor = UiKit.Accent,
			BarTextColor = Colors.White
		};

		return new Window(root);
	}
}
