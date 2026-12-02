using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using LayoutPanel = Microsoft.Maui.Platform.LayoutPanel;
using MauiPanel = Microsoft.Maui.Platform.MauiPanel;
using WSize = global::Windows.Foundation.Size;

namespace Microsoft.Maui.DeviceTests.Handlers.Layout
{
	public partial class LayoutHandlerTests
	{
		[Theory]
		[InlineData(98.5, 99.5)]
		[InlineData(99.5, 98.5)]
		public async Task LayoutRemeasuresAtFinalWidth(double measuredWidth, double arrangedWidth)
		{
			await InvokeOnMainThreadAsync(() =>
			{
				var layout = new RecordingLayout();
				var panel = new TestLayoutPanel { CrossPlatformLayout = layout };

				panel.MeasureForTest(new WSize(measuredWidth, double.PositiveInfinity));
				panel.ArrangeForTest(new WSize(arrangedWidth, 100));

				Assert.Equal(2, layout.Measurements.Count);
				Assert.Equal(arrangedWidth, layout.Measurements[1].Width);
				Assert.Equal(double.PositiveInfinity, layout.Measurements[1].Height);
				Assert.Equal(arrangedWidth, layout.ArrangedBounds.Width);
				Assert.Equal(layout.MeasuredRows, layout.ArrangedRows);

				panel.ArrangeForTest(new WSize(arrangedWidth, 100));
				Assert.Equal(2, layout.Measurements.Count);
			});
		}

		[Fact]
		public async Task UnboundedMeasureWidthIsPreservedDuringArrange()
		{
			await InvokeOnMainThreadAsync(() =>
			{
				var layout = new RecordingLayout();
				var panel = new TestLayoutPanel { CrossPlatformLayout = layout };

				panel.MeasureForTest(new WSize(double.PositiveInfinity, 100));
				panel.ArrangeForTest(new WSize(99.5, 100));

				Assert.Single(layout.Measurements);
				Assert.Equal(double.PositiveInfinity, layout.Measurements[0].Width);
				Assert.Equal(99.5, layout.ArrangedBounds.Width);
			});
		}

		[Theory]
		[InlineData(945.3333129882812, 1.5, 1418)]
		[InlineData(1203.5555419921875, 1.125, 1354)]
		public void PixelAlignedWidthDoesNotRoundDownDuringMeasure(double width, double scale, double pixel)
		{
			var adjusted = MauiPanel.AdjustMeasureWidth(width, scale);

			Assert.True(width * scale < pixel);
			Assert.True(adjusted * scale >= pixel);
		}

		[Theory]
		[InlineData(98.5, 1)]
		[InlineData(99.3, 1.5)]
		[InlineData(double.PositiveInfinity, 1.5)]
		public void UnalignedAndUnboundedWidthsAreNotExpanded(double width, double scale)
		{
			Assert.Equal(width, MauiPanel.AdjustMeasureWidth(width, scale));
		}

		sealed class TestLayoutPanel : LayoutPanel
		{
			public WSize MeasureForTest(WSize size) => base.MeasureOverride(size);
			public WSize ArrangeForTest(WSize size) => base.ArrangeOverride(size);
		}

		sealed class RecordingLayout : ICrossPlatformLayout
		{
			public List<Graphics.Size> Measurements { get; } = new();
			public Graphics.Rect ArrangedBounds { get; private set; }
			public int MeasuredRows { get; private set; }
			public int ArrangedRows { get; private set; }

			public Graphics.Size CrossPlatformMeasure(double widthConstraint, double heightConstraint)
			{
				Measurements.Add(new Graphics.Size(widthConstraint, heightConstraint));
				MeasuredRows = widthConstraint < 99 ? 2 : 1;
				return new Graphics.Size(99, MeasuredRows * 33);
			}

			public Graphics.Size CrossPlatformArrange(Graphics.Rect bounds)
			{
				ArrangedBounds = bounds;
				ArrangedRows = bounds.Width < 99 ? 2 : 1;
				return bounds.Size;
			}
		}

		string GetNativeText(UIElement view)
		{
			return (view as TextBlock).Text;
		}

		double GetNativeChildCount(LayoutHandler layoutHandler)
		{
			return layoutHandler.PlatformView.Children.Count;
		}

		double GetNativeChildCount(object platformView)
		{
			return (platformView as LayoutPanel).Children.Count;
		}

		IReadOnlyList<UIElement> GetNativeChildren(LayoutHandler layoutHandler)
		{
			var views = new List<UIElement>();

			for (int i = 0; i < layoutHandler.PlatformView.Children.Count; i++)
			{
				views.Add(layoutHandler.PlatformView.Children[i]);
			}

			return views;
		}

		async Task AssertZIndexOrder(IReadOnlyList<UIElement> children)
		{
			// Lots of ways we could compare the two lists, but dumping them both to comma-separated strings
			// makes it easy to give the test useful output

			string expected = await InvokeOnMainThreadAsync(() =>
			{
				return children.OrderBy(platformView => GetNativeText(platformView))
					.Aggregate("", (str, platformView) => str + (str.Length > 0 ? ", " : "") + GetNativeText(platformView));
			});

			string actual = await InvokeOnMainThreadAsync(() =>
			{
				return children.Aggregate("", (str, platformView) => str + (str.Length > 0 ? ", " : "") + GetNativeText(platformView));
			});

			Assert.Equal(expected, actual);
		}
	}
}
