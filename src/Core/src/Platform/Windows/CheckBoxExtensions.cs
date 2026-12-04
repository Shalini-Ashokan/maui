using Microsoft.Maui.Graphics;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.Maui.Platform
{
	public static class CheckBoxExtensions
	{
		public static void UpdateIsChecked(this CheckBox platformCheckBox, ICheckBox check)
		{
			platformCheckBox.IsChecked = check.IsChecked;
		}

		internal static void UpdateBackgroundResources(this CheckBox platformCheckBox, ICheckBox check)
		{
			var brush = check.Background.IsNullOrEmpty() || check.Background is ImageSourcePaint
				? null
				: platformCheckBox.Background;

			if (brush is null)
				platformCheckBox.Resources.RemoveKeys(_backgroundResourceKeys);
			else
				platformCheckBox.Resources.SetValueForAllKey(_backgroundResourceKeys, brush);

			platformCheckBox.RefreshThemeResources();
		}

		// WinUI's state storyboards replace the root background, not just the check mark fill.
		static readonly string[] _backgroundResourceKeys =
		{
			"CheckBoxBackgroundUnchecked",
			"CheckBoxBackgroundUncheckedPointerOver",
			"CheckBoxBackgroundUncheckedPressed",
			"CheckBoxBackgroundUncheckedDisabled",
			"CheckBoxBackgroundChecked",
			"CheckBoxBackgroundCheckedPointerOver",
			"CheckBoxBackgroundCheckedPressed",
			"CheckBoxBackgroundCheckedDisabled",
			"CheckBoxBackgroundIndeterminate",
			"CheckBoxBackgroundIndeterminatePointerOver",
			"CheckBoxBackgroundIndeterminatePressed",
			"CheckBoxBackgroundIndeterminateDisabled",
		};

		public static void UpdateForeground(this CheckBox platformCheckBox, ICheckBox check)
		{
			var tintBrush = check.Foreground?.ToPlatform();

			if (tintBrush == null)
			{
				platformCheckBox.Resources.RemoveKeys(_tintColorResourceKeys);
				platformCheckBox.Foreground = null;
			}
			else
			{
				platformCheckBox.Resources.SetValueForAllKey(_tintColorResourceKeys, tintBrush);
				platformCheckBox.Foreground = tintBrush;
			}

			platformCheckBox.RefreshThemeResources();
		}

		// ResourceKeys controlling the stroke and the checked fill color of the CheckBox.
		// https://docs.microsoft.com/en-us/windows/winui/api/microsoft.ui.xaml.controls.checkbox?view=winui-3.0#control-style-and-template
		static readonly string[] _tintColorResourceKeys =
		{
			"CheckBoxCheckBackgroundFillChecked",
			"CheckBoxCheckBackgroundFillCheckedPointerOver",
			"CheckBoxCheckBackgroundFillCheckedPressed",
			"CheckBoxCheckBackgroundFillCheckedDisabled",
			"CheckBoxCheckBackgroundStrokeUnchecked",
			"CheckBoxCheckBackgroundStrokeUncheckedPointerOver",
			"CheckBoxCheckBackgroundStrokeUncheckedPressed",
			"CheckBoxCheckBackgroundStrokeUncheckedDisabled",
			"CheckBoxCheckBackgroundStrokeChecked",
			"CheckBoxCheckBackgroundStrokeCheckedPointerOver",
			"CheckBoxCheckBackgroundStrokeCheckedPressed",
			"CheckBoxCheckBackgroundStrokeCheckedDisabled",
			"CheckBoxCheckBackgroundStrokeIndeterminate",
			"CheckBoxCheckBackgroundStrokeIndeterminatePointerOver",
			"CheckBoxCheckBackgroundStrokeIndeterminatePressed",
			"CheckBoxCheckBackgroundStrokeIndeterminateDisabled",
		};
	}
}