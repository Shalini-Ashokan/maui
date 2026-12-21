using System;
using CoreAnimation;
using CoreGraphics;
using Microsoft.Maui.Graphics;
using ObjCRuntime;
using UIKit;

namespace Microsoft.Maui.Platform
{
	public static class TransformationExtensions
	{
		public static void UpdateTransformation(this UIView platformView, IView? view)
		{
			CALayer? layer = platformView.Layer;
			CGPoint? originalAnchor = layer?.AnchorPoint;

			platformView.UpdateTransformation(view, layer, originalAnchor);
		}

		public static void UpdateTransformation(this UIView platformView, IView? view, CALayer? layer, CGPoint? originalAnchor)
		{
			if (view == null)
				return;

			var anchorX = (float)view.AnchorX;
			var anchorY = (float)view.AnchorY;
			var translationX = (float)view.TranslationX;
			var translationY = (float)view.TranslationY;
			var rotationX = (float)view.RotationX;
			var rotationY = (float)view.RotationY;
			var rotation = (float)view.Rotation;
			var scale = (float)view.Scale;
			var scaleX = (float)view.ScaleX * scale;
			var scaleY = (float)view.ScaleY * scale;
			var size = view.Handler is IPageHandler ? platformView.Bounds.Size.ToSize() : view.Frame.Size;
			var width = (float)size.Width;
			var height = (float)size.Height;

			var shouldUpdate =
				width > 0 &&
				height > 0 &&
				view.Parent != null;

			if (!shouldUpdate)
				return;

			const double epsilon = 0.001;

			var transform = CATransform3D.Identity;

			// Position is relative to anchor point
			if (Math.Abs(anchorX - .5) > epsilon)
				transform = transform.Translate((anchorX - .5f) * width, 0, 0);

			if (Math.Abs(anchorY - .5) > epsilon)
				transform = transform.Translate(0, (anchorY - .5f) * height, 0);

			if (Math.Abs(translationX) > epsilon || Math.Abs(translationY) > epsilon)
				transform = transform.Translate(translationX, translationY, 0);

			// Not just an optimization, iOS will not "pixel align" a view which has M34 set
			if (Math.Abs(rotationY % 180) > epsilon || Math.Abs(rotationX % 180) > epsilon)
				transform.M34 = 1.0f / -400f;

			if (Math.Abs(rotationX % 360) > epsilon)
				transform = transform.Rotate(rotationX * MathF.PI / 180.0f, 1.0f, 0.0f, 0.0f);

			if (Math.Abs(rotationY % 360) > epsilon)
				transform = transform.Rotate(rotationY * MathF.PI / 180.0f, 0.0f, 1.0f, 0.0f);

			transform = transform.Rotate(rotation * MathF.PI / 180.0f, 0.0f, 0.0f, 1.0f);

			if (Math.Abs(scaleX - 1) > epsilon || Math.Abs(scaleY - 1) > epsilon)
				transform = transform.Scale(scaleX, scaleY, scale);

			// TODO: Use the thread var when porting the Device class.
			if (Foundation.NSThread.IsMain)
			{
				ApplyTransformation(platformView, layer, anchorX, anchorY, transform);
			}
			else
			{
				DispatchTransformationUpdate(platformView, layer, anchorX, anchorY, transform);
			}
		}

		static void DispatchTransformationUpdate(UIView platformView, CALayer? layer, float anchorX, float anchorY, CATransform3D transform)
		{
			CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(() => ApplyTransformation(platformView, layer, anchorX, anchorY, transform));
		}

		static void ApplyTransformation(UIView platformView, CALayer? layer, float anchorX, float anchorY, CATransform3D transform)
		{
			if (layer is not null)
			{
				var anchor = new CGPoint(anchorX, anchorY);
				var geometryChanged = layer.AnchorPoint != anchor || !layer.Transform.Equals(transform);
				layer.AnchorPoint = anchor;
				layer.Transform = transform;
				if (geometryChanged && platformView.Superview is ContentView parent)
				{
					parent.InvalidateContentClip(platformView);
				}
			}
		}
	}
}