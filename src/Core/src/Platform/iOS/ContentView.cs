using System;
using CoreAnimation;
using CoreGraphics;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;
using Microsoft.Maui.Handlers;
using ObjCRuntime;
using UIKit;

namespace Microsoft.Maui.Platform
{
	public class ContentView : MauiView
	{
		WeakReference<IBorderStroke>? _clip;
		CAShapeLayer? _contentMask;

		// When the BorderHandler sets the content UIView, it tags it with this so we can 
		// verify we're using the correct subview for masking (and any other purposes)
		internal const nint ContentTag = 0x63D2A0;

		public ContentView()
		{
			if (OperatingSystem.IsIOSVersionAtLeast(13) || OperatingSystem.IsMacCatalystVersionAtLeast(13, 1))
				Layer.CornerCurve = CACornerCurve.Continuous; // Available from iOS 13. More info: https://developer.apple.com/documentation/quartzcore/calayercornercurve/3152600-continuous
		}

		private protected ContentView(NativeHandle handle)
			: base(handle)
		{
		}

		internal bool ShouldPassThroughSelfHit =>
			CrossPlatformLayout is IContentView { Handler: IContentViewHandler, PresentedContent: { Visibility: Visibility.Collapsed, InputTransparent: true } } &&
			BackgroundColor is null &&
			GestureRecognizers is not { Length: > 0 } &&
			Interactions is not { Length: > 0 };

		/// <inheritdoc/>
		/// <remarks>A passive ContentView does not intercept hits when its presented content is collapsed and input-transparent.</remarks>
		public override UIView? HitTest(CGPoint point, UIEvent? uievent)
		{
			var hitView = base.HitTest(point, uievent);
			if (hitView is not null && Equals(hitView) && ShouldPassThroughSelfHit)
			{
				return null;
			}

			return hitView;
		}

		public override void LayoutSubviews()
		{
			base.LayoutSubviews();

			UpdateClip();
		}

		internal IBorderStroke? Clip
		{
			get => _clip is not null && _clip.TryGetTarget(out var clip) ? clip : null;
			set
			{
				_clip = value is null ? null : new(value);

				if (value is not null)
				{
					UpdateClip();
				}
			}
		}

		UIView? PlatformContent
		{
			get
			{
				// It's a fair bet that Subviews[0] will always be the content for the ContentView
				// But just in case, we're going to iterate over the views and check the tag
				foreach (var subview in Subviews)
				{
					if (subview.Tag == ContentTag)
					{
						return subview;
					}
				}

				return null;
			}
		}

		void RemoveContentMask()
		{
			if (_contentMask is not null && _contentMask.Handle != IntPtr.Zero)
			{
				_contentMask.RemoveFromSuperLayer();
			}
			_contentMask = null;
		}

		void UpdateClip()
		{
			var content = PlatformContent;

			if (Clip is null || Bounds == CGRect.Empty || content == null || content.Bounds == CGRect.Empty)
			{
				RemoveContentMask();
				return;
			}

			_contentMask ??= new StaticCAShapeLayer();

			var bounds = Bounds;

			var strokeThickness = (float)Clip.StrokeThickness;

			// We need to inset the content clipping by the width of the stroke on both sides
			// (top and bottom, left and right), so we remove it twice from the total width/height 
			var strokeInset = 2 * strokeThickness;
			var clipWidth = (float)bounds.Width - strokeInset;
			var clipHeight = (float)bounds.Height - strokeInset;

			var clipBounds = new RectF(0, 0, clipWidth, clipHeight);
			_contentMask.Path = GetClipPath(clipBounds, strokeThickness);

			// The mask lives on the child layer, but its shape must stay in the border's coordinate space.
			var contentLayer = content.Layer;
			var clipCenter = new CGPoint(bounds.GetMidX(), bounds.GetMidY());
			var maskTransform = CGAffineTransform.MakeIdentity();
			CGPoint? maskPosition = null;
			if (contentLayer.Transform.IsAffine)
			{
				var transform = contentLayer.AffineTransform;
				if (transform.A * transform.D != transform.B * transform.C)
				{
					transform.Tx = 0;
					transform.Ty = 0;
					maskTransform = transform.Invert();
					maskPosition = contentLayer.ConvertPointFromLayer(clipCenter, Layer);
				}
			}

			_contentMask.Bounds = clipBounds;
			// A perspective or singular transform has no affine inverse for this mask.
			_contentMask.Position = maskPosition ?? new CGPoint(clipCenter.X - content.Frame.X, clipCenter.Y - content.Frame.Y);
			_contentMask.AffineTransform = maskTransform;

			// Set the mask on the content, if it isn't already
			if (contentLayer.Mask != _contentMask)
			{
				contentLayer.Mask = _contentMask;
			}
		}

		internal void InvalidateContentClip(UIView content)
		{
			if (Clip is not null && content.Tag == ContentTag)
			{
				SetNeedsLayout();
			}
		}

		CGPath? GetClipPath(RectF bounds, float strokeThickness)
		{
			IShape? clipShape = Clip?.Shape;
			PathF? path;

			if (clipShape is IRoundRectangle roundRectangle)
				path = roundRectangle.InnerPathForBounds(bounds, strokeThickness, includeShapeStroke: true);
			else
				path = clipShape is IShapeWithStroke shapeWithStroke
					? shapeWithStroke.PathForBounds(bounds, includeStroke: true)
					: clipShape?.PathForBounds(bounds);

			return path?.AsCGPath();
		}

		public override void WillRemoveSubview(UIView uiview)
		{
			// Make sure we're not holding a mask for content we no longer own
			if (uiview == PlatformContent)
			{
				RemoveContentMask();
			}

			base.WillRemoveSubview(uiview);
		}
	}
}
