using System;
using System.Threading.Tasks;
using Microsoft.Maui.DeviceTests.Stubs;
using Microsoft.Maui.Platform;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;

namespace Microsoft.Maui.DeviceTests
{
	public partial class CheckBoxHandlerTests
	{
		[Theory]
		[InlineData(ElementTheme.Light, false)]
		[InlineData(ElementTheme.Light, true)]
		[InlineData(ElementTheme.Dark, false)]
		[InlineData(ElementTheme.Dark, true)]
		public async Task BackgroundPersistsAcrossVisualStates(ElementTheme theme, bool isChecked)
		{
			var checkBox = new CheckBoxStub
			{
				Background = new SolidPaint(Colors.LightSalmon),
				IsChecked = isChecked
			};

			await AttachAndRun(checkBox, handler =>
			{
				var platformCheckBox = handler.PlatformView;
				platformCheckBox.RequestedTheme = theme;
				platformCheckBox.ApplyTemplate();
				var root = platformCheckBox.GetDescendantByName<Grid>("RootGrid");
				Assert.NotNull(root);

				var prefix = isChecked ? "Checked" : "Unchecked";
				foreach (var state in new[] { "Normal", "PointerOver", "Pressed", "Normal", "Disabled" })
				{
					Assert.True(VisualStateManager.GoToState(platformCheckBox, prefix + state, false));
					var background = Assert.IsType<SolidColorBrush>(root.Background);
					Assert.Equal(Colors.LightSalmon.ToWindowsColor(), background.Color);
				}
			});
		}

		[Theory]
		[InlineData(ElementTheme.Light, false)]
		[InlineData(ElementTheme.Light, true)]
		[InlineData(ElementTheme.Dark, false)]
		[InlineData(ElementTheme.Dark, true)]
		public async Task BackgroundUpdatesAndResetsAfterHover(ElementTheme theme, bool isChecked)
		{
			var checkBox = new CheckBoxStub { IsChecked = isChecked };

			await AttachAndRun(checkBox, handler =>
			{
				var platformCheckBox = handler.PlatformView;
				platformCheckBox.RequestedTheme = theme;
				platformCheckBox.ApplyTemplate();
				var root = platformCheckBox.GetDescendantByName<Grid>("RootGrid");
				Assert.NotNull(root);

				var prefix = isChecked ? "Checked" : "Unchecked";
				Assert.True(VisualStateManager.GoToState(platformCheckBox, prefix + "PointerOver", false));
				var original = Assert.IsType<SolidColorBrush>(root.Background);
				var originalColor = original.Color;
				var originalOpacity = original.Opacity;

				foreach (var color in new[] { Colors.LightSalmon, Colors.LightSkyBlue, Colors.Transparent })
				{
					checkBox.Background = new SolidPaint(color);
					handler.UpdateValue(nameof(ICheckBox.Background));
					Assert.True(VisualStateManager.GoToState(platformCheckBox, prefix + "Normal", false));
					Assert.True(VisualStateManager.GoToState(platformCheckBox, prefix + "PointerOver", false));
					var background = Assert.IsType<SolidColorBrush>(root.Background);
					Assert.Equal(color.ToWindowsColor(), background.Color);
				}

				checkBox.Background = null;
				handler.UpdateValue(nameof(ICheckBox.Background));
				Assert.True(VisualStateManager.GoToState(platformCheckBox, prefix + "Normal", false));
				Assert.True(VisualStateManager.GoToState(platformCheckBox, prefix + "PointerOver", false));
				var restored = Assert.IsType<SolidColorBrush>(root.Background);
				Assert.Equal(originalColor, restored.Color);
				Assert.Equal(originalOpacity, restored.Opacity);
			});
		}

		CheckBox GetNativeCheckBox(CheckBoxHandler checkBoxHandler) =>
			checkBoxHandler.PlatformView;

		bool GetNativeIsChecked(CheckBoxHandler checkBoxHandler) =>
			(bool)GetNativeCheckBox(checkBoxHandler).IsChecked;

		async Task ValidateColor(ICheckBox checkBoxStub, Color color, Action action = null)
		{
			var expected = await GetValueAsync(checkBoxStub, handler =>
			{
				var native = GetNativeCheckBox(handler);
				action?.Invoke();

				var foreground = native.Foreground;

				if (foreground is SolidColorBrush solidColorBrush)
					return solidColorBrush.Color.ToColor();

				return null;
			});

			Assert.Equal(expected, color);
		}
	}
}
