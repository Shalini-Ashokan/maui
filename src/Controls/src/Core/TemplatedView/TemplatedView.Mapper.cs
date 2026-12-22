using Microsoft.Maui.Handlers;

namespace Microsoft.Maui.Controls
{
	public partial class TemplatedView
	{
		internal static new void RemapForControls()
		{
			ContentViewHandler.Mapper.ReplaceMapping<TemplatedView, IContentViewHandler>(
				nameof(Maui.ILayout.ClipsToBounds), MapClipsToBounds);
		}

		static void MapClipsToBounds(IContentViewHandler handler, TemplatedView view)
		{
#if IOS || MACCATALYST
			if (handler?.PlatformView is { } platformView)
				platformView.ClipsToBounds = view.IsClippedToBounds;
#elif ANDROID || WINDOWS
			handler?.PlatformView?.SetClipsToBounds(view.IsClippedToBounds);
#endif
		}
	}
}
