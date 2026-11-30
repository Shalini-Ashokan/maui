using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Handlers.Compatibility;
using Microsoft.Maui.DeviceTests.Stubs;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using Xunit;

namespace Microsoft.Maui.DeviceTests
{
	/// <summary>
	/// Reuses every NavigationPageTests fact/theory under NavigationViewHandler instead of the
	/// base class's NavigationRenderer. Same pattern as ShellHandlerSubclasses.Android.cs.
	/// TabbedPage stays on TabbedRenderer here; its handler migration is out of scope.
	/// </summary>
	[Category(TestCategory.NavigationPage)]
	[Collection(ControlsHandlerTestBase.RunInNewWindowCollection)]
	[Trait(RendererHandlerVariant.NavigationViewVariantTraitName, RendererHandlerVariant.NavigationViewHandler)] // See RendererHandlerVariant.cs
	public class NavigationPageNavigationHandlerTests : NavigationPageTests
	{
		protected override void RegisterNavigationPageHandlers(IMauiHandlersCollection handlers)
		{
			handlers.AddHandler(typeof(Toolbar), typeof(ToolbarHandler));
			handlers.AddHandler(typeof(NavigationPage), typeof(NavigationViewHandler));
			handlers.AddHandler(typeof(TabbedPage), typeof(TabbedRenderer));
		}

		[Theory]
		[InlineData(NavigationType.Pop)]
		[InlineData(NavigationType.Push)]
		[InlineData(NavigationType.PopToRoot)]
		public async Task NavigationStartedFromLoadedRunsAfterNavigatedTo(NavigationType navigationType)
		{
			SetupBuilder();
			var pageA = new ContentPage();
			var pageB = new ContentPage();
			var pageC = new ContentPage();
			var navPage = new NavigationPage(pageA);

			await CreateHandlerAndAddToWindow<WindowHandlerStub>(new Window(navPage), async _ =>
			{
				await OnNavigatedToAsync(pageA);

				var events = new List<string>();
				var navigationStarted = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
				Task<Page> popTask = null;
				Page currentAfterLoadedNavigation = null;
				Page previousPage = null;
				Page destinationPage = null;
				pageA.NavigatedFrom += (_, args) => destinationPage = args.DestinationPage;
				pageB.Loaded += (_, _) =>
				{
					events.Add("Loaded");
					try
					{
						var navigationTask = navigationType switch
						{
							NavigationType.Pop => popTask = navPage.PopAsync(false),
							NavigationType.Push => navPage.PushAsync(pageC, false),
							NavigationType.PopToRoot => navPage.PopToRootAsync(false),
							_ => throw new ArgumentOutOfRangeException(nameof(navigationType))
						};
						currentAfterLoadedNavigation = navPage.CurrentPage;
						navigationStarted.TrySetResult(navigationTask);
					}
					catch (Exception ex)
					{
						navigationStarted.TrySetException(ex);
					}
				};
				pageB.NavigatedTo += (_, args) =>
				{
					events.Add($"NavigatedTo(current={navPage.CurrentPage == pageB})");
					previousPage = args.PreviousPage;
				};
				pageB.NavigatingFrom += (_, _) => events.Add("NavigatingFrom");

				await navPage.PushAsync(pageB, false).WaitAsync(TimeSpan.FromSeconds(5));
				var secondNavigation = await navigationStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
				await secondNavigation.WaitAsync(TimeSpan.FromSeconds(5));

				Assert.Equal(new[] { "Loaded", "NavigatedTo(current=True)", "NavigatingFrom" }, events);
				Assert.Same(pageB, currentAfterLoadedNavigation);
				Assert.Same(pageA, previousPage);
				Assert.Same(pageB, destinationPage);
				Assert.Same(navigationType == NavigationType.Push ? pageC : pageA, navPage.CurrentPage);
				if (popTask is not null)
					Assert.Same(pageB, await popTask);
			});
		}
	}
}
