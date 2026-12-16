#nullable enable
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using UIKit;
using Xunit;
using static Microsoft.Maui.DeviceTests.AssertHelpers;

namespace Microsoft.Maui.DeviceTests
{
	public partial class ButtonTests
	{
		UIButton GetPlatformButton(ButtonHandler buttonHandler) =>
			(UIButton)buttonHandler.PlatformView;

		Task<string?> GetPlatformText(ButtonHandler buttonHandler)
		{
			return InvokeOnMainThreadAsync(() => GetPlatformButton(buttonHandler).CurrentTitle);
		}

		Task<(string? Value, double CharacterSpacing)> GetPlatformAttributedText(ButtonHandler buttonHandler)
		{
			return InvokeOnMainThreadAsync(() =>
			{
				var attributedTitle = GetPlatformButton(buttonHandler).CurrentAttributedTitle;

				return (attributedTitle?.Value, attributedTitle?.GetCharacterSpacing() ?? 0);
			});
		}

		UILineBreakMode GetPlatformLineBreakMode(ButtonHandler buttonHandler) =>
			GetPlatformButton(buttonHandler).TitleLabel.LineBreakMode;

		Task<bool> GetPlatformIsVisible(ButtonHandler buttonHandler)
		{
			return InvokeOnMainThreadAsync(() =>
			{
				var nativeView = GetPlatformButton(buttonHandler);
				return !nativeView.Hidden;
			});
		}

		[Fact("Clicked works after GC")]
		public async Task ClickedWorksAfterGC()
		{
			bool fired = false;
			var button = new Button();
			button.Clicked += (sender, e) => fired = true;
			var handler = await CreateHandlerAsync<ButtonHandler>(button);

			await Task.Yield();
			GC.Collect();
			GC.WaitForPendingFinalizers();

			await InvokeOnMainThreadAsync(() => handler.PlatformView.SendActionForControlEvents(UIControlEvent.TouchUpInside));
			Assert.True(fired, "Button.Clicked did not fire!");
		}

		[Theory]
		[InlineData(FlowDirection.LeftToRight, 12, 24)]
		[InlineData(FlowDirection.RightToLeft, 24, 12)]
		public async Task ConfiguredButtonHonorsContentLayoutAndPadding(FlowDirection direction, int leading, int trailing)
		{
			var button = new Button
			{
				Text = "Save",
				ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Top, 10),
				Padding = new Thickness(12, 8, 24, 16),
				FlowDirection = direction
			};
			var handler = await CreateHandlerAsync<ButtonHandler>(button);

			await InvokeOnMainThreadAsync(() =>
			{
				var platformButton = GetPlatformButton(handler);
				var initialConfiguration = UIButtonConfiguration.PlainButtonConfiguration;
				initialConfiguration.ImagePlacement = NSDirectionalRectEdge.Bottom;
				initialConfiguration.ImagePadding = 3;
				var initialInsets = new NSDirectionalEdgeInsets(4, 5, 6, 7);
				initialConfiguration.ContentInsets = initialInsets;
				platformButton.Configuration = initialConfiguration;
				platformButton.SetImage(UIImage.GetSystemImage("star.fill"), UIControlState.Normal);

				var layout = (ICrossPlatformLayout)button;
				var bounds = new Rect(0, 0, 200, 100);
				layout.CrossPlatformArrange(bounds);

				var configuration = platformButton.Configuration!;
				Assert.Equal(NSDirectionalRectEdge.Top, configuration.ImagePlacement);
				Assert.Equal(10, (double)configuration.ImagePadding);
				Assert.Equal(8, (double)configuration.ContentInsets.Top);
				Assert.Equal(leading, (double)configuration.ContentInsets.Leading);
				Assert.Equal(16, (double)configuration.ContentInsets.Bottom);
				Assert.Equal(trailing, (double)configuration.ContentInsets.Trailing);

				button.ClearValue(Button.ContentLayoutProperty);
				button.ClearValue(Button.PaddingProperty);
				layout.CrossPlatformArrange(bounds);

				configuration = platformButton.Configuration!;
				Assert.Equal(NSDirectionalRectEdge.Bottom, configuration.ImagePlacement);
				Assert.Equal(3, (double)configuration.ImagePadding);
				Assert.Equal(initialInsets, configuration.ContentInsets);
			});
		}

		[Fact]
		public async Task ImageButtonHonorsPaddingWhenConfigurationIsSetAfterMapping()
		{
			var button = new ImageButton { Padding = new Thickness(12, 8, 24, 16) };
			var handler = await CreateHandlerAsync<ImageButtonHandler>(button);

			await InvokeOnMainThreadAsync(() =>
			{
				var platformButton = handler.PlatformView;
				platformButton.Configuration = UIButtonConfiguration.PlainButtonConfiguration;

				((ICrossPlatformLayout)button).CrossPlatformArrange(new Rect(0, 0, 100, 100));

				var insets = platformButton.Configuration!.ContentInsets;
				Assert.Equal(8, (double)insets.Top);
				Assert.Equal(12, (double)insets.Leading);
				Assert.Equal(16, (double)insets.Bottom);
				Assert.Equal(24, (double)insets.Trailing);

				button.ClearValue(ImageButton.PaddingProperty);
				((ICrossPlatformLayout)button).CrossPlatformArrange(new Rect(0, 0, 100, 100));
				Assert.Equal(default(NSDirectionalEdgeInsets), platformButton.Configuration!.ContentInsets);
			});
		}

		[Fact]
		public async Task StockImageButtonImageFillsPaddedBounds()
		{
			var button = new ImageButton { Background = new SolidColorBrush(Colors.Blue), Padding = new Thickness(8) };
			var handler = await CreateHandlerAsync<ImageButtonHandler>(button);

			await InvokeOnMainThreadAsync(async () =>
			{
				button.Source = ImageSource.FromFile("red.png");
				await AssertEventually(() => handler.PlatformView.CurrentImage is not null);
				button.Measure(120, 120);
				button.Arrange(new Rect(0, 0, 120, 120));
				var container = handler.ContainerView;
				Assert.NotNull(container);
				container.LayoutIfNeeded();
				handler.PlatformView.LayoutIfNeeded();

				using var bitmap = await handler.PlatformView.ToBitmap(MauiContext);
				bitmap.AssertColorAtPoint(UIColor.Blue, 4, 60);
				bitmap.AssertColorAtPoint(UIColor.Red, 9, 9);
				bitmap.AssertColorAtPoint(UIColor.Red, 110, 9);
				bitmap.AssertColorAtPoint(UIColor.Red, 9, 110);
				bitmap.AssertColorAtPoint(UIColor.Red, 110, 110);
			});
		}

		[Theory("Button with image lays out correctly")]
		[InlineData(true)]
		[InlineData(false)]
		public async Task ButtonWithImage(bool includeText)
		{
			var gridHeight = 300;
			var gridWidth = 300;

			var button = new Button { BackgroundColor = Colors.Yellow, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center };
			if (includeText)
			{
				button.Text = "Hello world!";
			}

			var layout = new Grid() { HeightRequest = gridHeight, WidthRequest = gridWidth, BackgroundColor = Colors.Blue };
			layout.Add(button);

			var buttonHandler = await CreateHandlerAsync<ButtonHandler>(button);
			var handler = await CreateHandlerAsync<LayoutHandler>(layout);

			await InvokeOnMainThreadAsync(async () =>
			{
				button.ImageSource = ImageSource.FromFile("red.png");

				// Wait for image to load and force the grid to measure itself again
				await Task.Delay(1000);

				// The layout and buttons are not connected to a window, so the measure invalidation won't propagate.
				// Therefore, we have to invalidate and measure the layout manually.
				layout.InvalidateMeasure();
				layout.Measure(double.PositiveInfinity, double.PositiveInfinity);

				await handler.ToPlatform().AssertContainsColor(Colors.Blue, MauiContext); // Grid renders
				await handler.ToPlatform().AssertContainsColor(Colors.Red, MauiContext); // Image within button renders
				await handler.ToPlatform().AssertContainsColor(Colors.Yellow, MauiContext); // Button renders
			});

			// red.png is 100x100
			Assert.True(button.Width > 100, $"Button should have larger width than its image. Exepected: 100>, was {button.Width}");
			Assert.True(button.Height > 100, $"Button should have larger height than its image. Exepected: 100>, was {button.Height}");

			Assert.True(button.Width < gridWidth, $"Button shouldn't occupy entire layout width. Expected: {gridWidth}<, was {button.Width}");
			Assert.True(button.Height < gridHeight, $"Button shouldn't occupy entire layout height. Expected: {gridHeight}<, was {button.Height}");
		}

		[Theory]
		[InlineData(false, TextTransform.Default, "Initial", "Updated")]
		[InlineData(true, TextTransform.Default, "Initial", "Updated")]
		[InlineData(false, TextTransform.Uppercase, "INITIAL", "UPDATED")]
		[Description("The Text property of a Button should update the native attributed title when CharacterSpacing is applied")]
		public async Task TextUpdatesAttributedTitleWhenCharacterSpacingApplied(bool useContentLayout, TextTransform textTransform, string initialText, string updatedText)
		{
			EnsureHandlerCreated(builder =>
			{
				builder.ConfigureMauiHandlers(handlers =>
				{
					handlers.AddHandler<Button, ButtonHandler>();
				});
			});

			var button = new Button
			{
				Text = "Initial",
				CharacterSpacing = 15,
				TextTransform = textTransform
			};

			if (useContentLayout)
				button.ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Right, 8);

			await CreateHandlerAndAddToWindow(button, async () =>
			{
				var handler = Assert.IsType<ButtonHandler>(button.Handler);
				var initialAttributedText = await GetPlatformAttributedText(handler);

				Assert.Equal(initialText, initialAttributedText.Value);
				Assert.Equal(button.CharacterSpacing, initialAttributedText.CharacterSpacing);

				button.Text = "Updated";
				var updatedAttributedText = await GetPlatformAttributedText(handler);

				Assert.Equal(updatedText, updatedAttributedText.Value);
				Assert.Equal(button.CharacterSpacing, updatedAttributedText.CharacterSpacing);
			});
		}

		[Fact]
		[Description("Changing the Text of a Button in a window should not fade its title label out")]
		public async Task TextChangeKeepsTitleLabelVisible()
		{
			EnsureHandlerCreated(builder =>
			{
				builder.ConfigureMauiHandlers(handlers =>
				{
					handlers.AddHandler<Button, ButtonHandler>();
				});
			});

			var button = new Button { Text = "Initial" };

			await CreateHandlerAndAddToWindow<ButtonHandler>(button, async handler =>
			{
				var titleLabel = GetPlatformButton(handler).TitleLabel;
				await AssertEventually(() => titleLabel.Bounds.Width > 0);

				button.Text = "Updated with a much longer title";

				// A system UIButton cross-fades its title on change. The fade-out sets the label's
				// alpha to 0 and only the animation's completion restores it.
				Assert.Equal(1, (double)titleLabel.Alpha);
				Assert.Null(titleLabel.Layer.AnimationForKey("opacity"));
			});
		}

		[Fact]
		[Description("The CornerRadius of a Button should match with native CornerRadius")]
		public async Task ButtonCornerRadius()
		{
			var button = new Button
			{
				CornerRadius = 15,
			};
			var expectedValue = button.CornerRadius;

			var handler = await CreateHandlerAsync<ButtonHandler>(button);
			var nativeView = GetPlatformButton(handler);
			await InvokeOnMainThreadAsync(() =>
			{
				var platformCornerRadius = nativeView.Layer.CornerRadius;
				Assert.Equal(expectedValue, platformCornerRadius);
			});
		}
	}
}
