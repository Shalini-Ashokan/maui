#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Maui.Graphics;
using Microsoft.UI.Xaml.Controls;
using WSize = global::Windows.Foundation.Size;

namespace Microsoft.Maui.Platform
{
	public abstract class MauiPanel : Panel, ICrossPlatformLayoutBacking, IVisualTreeElementProvidable
	{
		UIElementCollection? _cachedChildren;
		ICrossPlatformLayout? _crossPlatformLayout;
		bool _hasMeasure;
		double _measureWidth;
		double _measureHeight;

		[SuppressMessage("ApiDesign", "RS0030:Do not use banned APIs", Justification = "Panel.Children property is banned to enforce use of this CachedChildren property.")]
		internal UIElementCollection CachedChildren
		{
			get
			{
				_cachedChildren ??= Children;
				return _cachedChildren;
			}
		}

		public ICrossPlatformLayout? CrossPlatformLayout
		{
			get => _crossPlatformLayout;
			set
			{
				if (!ReferenceEquals(_crossPlatformLayout, value))
				{
					_crossPlatformLayout = value;
					_hasMeasure = false;
				}
			}
		}

		Size CrossPlatformMeasure(double widthConstraint, double heightConstraint)
		{
			return CrossPlatformLayout?.CrossPlatformMeasure(widthConstraint, heightConstraint) ?? Size.Zero;
		}

		Size CrossPlatformArrange(Rect bounds)
		{
			return CrossPlatformLayout?.CrossPlatformArrange(bounds) ?? Size.Zero;
		}

		// TODO: Possibly reconcile this code with ViewHandlerExtensions.MeasureVirtualView
		// If you make changes here please review if those changes should also
		// apply to ViewHandlerExtensions.MeasureVirtualView
		protected override WSize MeasureOverride(global::Windows.Foundation.Size availableSize)
		{
			if (CrossPlatformMeasure == null || (availableSize.Width * availableSize.Height == 0))
			{
				_hasMeasure = false;
				return base.MeasureOverride(availableSize);
			}

			var layout = CrossPlatformLayout;
			var measure = CrossPlatformMeasure(availableSize.Width, availableSize.Height);
			_hasMeasure = layout is not null && ReferenceEquals(layout, CrossPlatformLayout);
			_measureWidth = availableSize.Width;
			_measureHeight = availableSize.Height;

			measure.Width = Math.Max(measure.Width, 0);
			measure.Height = Math.Max(measure.Height, 0);

			return measure.ToPlatform();
		}

		protected override WSize ArrangeOverride(WSize finalSize)
		{
			if (CrossPlatformArrange == null)
			{
				return base.ArrangeOverride(finalSize);
			}

			var width = finalSize.Width;
			var height = finalSize.Height;

			// A native parent can arrange at a different width than it used for measurement.
			// Re-measure before arranging so wrapping descendants use the final width.
			if (_hasMeasure && double.IsFinite(_measureWidth) && _measureWidth != width)
			{
				CrossPlatformMeasure(width, _measureHeight);
				_measureWidth = width;
			}

			var actual = CrossPlatformArrange(new Rect(0, 0, width, height));

			return actual.ToPlatform();
		}

		internal double AdjustMeasureWidth(double width)
		{
			if (!UseLayoutRounding)
			{
				return width;
			}

			return AdjustMeasureWidth(width, XamlRoot?.RasterizationScale ?? 1);
		}

		internal static double AdjustMeasureWidth(double width, double scale)
		{
			if (width <= 0 || !double.IsFinite(width) || width >= float.MaxValue)
			{
				return width;
			}

			// WinUI uses float layout coordinates; avoid losing a pixel when an exact pixel
			// boundary is represented by the float immediately below it.
			var pixel = Math.Round(width * scale);
			var current = (float)width;
			var next = MathF.BitIncrement(current);
			return current * scale < pixel && next * scale >= pixel ? next : width;
		}

		IVisualTreeElement? IVisualTreeElementProvidable.GetElement()
		{
			if (CrossPlatformLayout is IVisualTreeElement layoutElement &&
				layoutElement.IsThisMyPlatformView(this))
			{
				return layoutElement;
			}

			return null;
		}
	}
}
