using System;
using Microsoft.Maui.Controls.Handlers.Compatibility;
using ObjCRuntime;
using UIKit;

namespace Microsoft.Maui.Controls
{
	public partial class Window
	{
		internal UIWindow NativeWindow =>
			(Handler?.PlatformView as UIWindow) ?? throw new InvalidOperationException("Window should have a UIWindow set.");

		partial void HandleLoadedPageDisconnect(Page page, ref bool disconnectHandled)
		{
			if (page is not Shell)
				return;

			disconnectHandled = true;
			var outgoingHandler = page.Handler;

			// The native window remains loaded when its root Shell is replaced.
			page.OnUnloaded(() =>
			{
				if (!ReferenceEquals(page.Handler, outgoingHandler) || page.Parent is not null || page.IsLoaded)
					return;

				page.DisconnectHandlers();

				// The compatibility renderer is itself a native controller.
				if (page.Handler is null && outgoingHandler is ShellRenderer renderer)
					renderer.Dispose();
			});
		}
	}
}