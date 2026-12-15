#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using WASDKListViewSelectionMode = Microsoft.UI.Xaml.Controls.ListViewSelectionMode;
using WASDKSelectionChangedEventArgs = Microsoft.UI.Xaml.Controls.SelectionChangedEventArgs;

namespace Microsoft.Maui.Controls.Handlers.Items
{
	public partial class SelectableItemsViewHandler<TItemsView> : StructuredItemsViewHandler<TItemsView> where TItemsView : SelectableItemsView
	{
		bool _ignorePlatformSelectionChange;
		bool _ignoreVirtualSelectionChange;
		PointerEventHandler _deselectPointerPressed;
		PointerEventHandler _deselectPointerCanceled;
		TappedEventHandler _deselectTapped;
		DoubleTappedEventHandler _deselectDoubleTapped;
		SelectorItem _deselectCandidate;
		object _deselectCandidateItem;
		int _deselectCandidateIndex = -1;

		protected override void ConnectHandler(ListViewBase platformView)
		{
			base.ConnectHandler(platformView);

			if (ItemsView != null)
			{
				ItemsView.SelectionChanged += VirtualSelectionChanged;
			}

			var newListViewBase = ListViewBase;

			if (newListViewBase != null)
			{
				newListViewBase.SetBinding(ListViewBase.SelectionModeProperty,
						new Microsoft.UI.Xaml.Data.Binding
						{
							Source = ItemsView,
							Path = new Microsoft.UI.Xaml.PropertyPath("SelectionMode"),
							Converter = new SelectionModeConvert(ItemsView),
							Mode = Microsoft.UI.Xaml.Data.BindingMode.TwoWay
						});

				newListViewBase.SelectionChanged += PlatformSelectionChanged;
				_deselectPointerPressed = OnDeselectPointerPressed;
				_deselectPointerCanceled = OnDeselectPointerCanceled;
				_deselectTapped = OnDeselectTapped;
				_deselectDoubleTapped = OnDeselectDoubleTapped;
				newListViewBase.AddHandler(UIElement.PointerPressedEvent, _deselectPointerPressed, true);
				newListViewBase.AddHandler(UIElement.PointerCanceledEvent, _deselectPointerCanceled, true);
				newListViewBase.AddHandler(UIElement.TappedEvent, _deselectTapped, true);
				newListViewBase.AddHandler(UIElement.DoubleTappedEvent, _deselectDoubleTapped, true);
			}

			UpdatePlatformSelection();
		}

		protected override void DisconnectHandler(ListViewBase platformView)
		{
			var oldListViewBase = platformView;

			if (oldListViewBase != null)
			{
				if (_deselectPointerPressed != null)
					oldListViewBase.RemoveHandler(UIElement.PointerPressedEvent, _deselectPointerPressed);
				if (_deselectPointerCanceled != null)
					oldListViewBase.RemoveHandler(UIElement.PointerCanceledEvent, _deselectPointerCanceled);
				if (_deselectTapped != null)
					oldListViewBase.RemoveHandler(UIElement.TappedEvent, _deselectTapped);
				if (_deselectDoubleTapped != null)
					oldListViewBase.RemoveHandler(UIElement.DoubleTappedEvent, _deselectDoubleTapped);
				_deselectPointerPressed = null;
				_deselectPointerCanceled = null;
				_deselectTapped = null;
				_deselectDoubleTapped = null;
				ClearDeselectCandidate();
				oldListViewBase.SelectionChanged -= PlatformSelectionChanged;
				oldListViewBase.ClearValue(ListViewBase.SelectionModeProperty);
			}

			if (ItemsView != null)
			{
				ItemsView.SelectionChanged -= VirtualSelectionChanged;
			}

			base.DisconnectHandler(platformView);
		}

		void OnDeselectPointerPressed(object sender, PointerRoutedEventArgs args)
		{
			ClearDeselectCandidate();
			if (ItemsView is not { SelectionMode: SelectionMode.SingleDeselect, IsEnabled: true } ||
				sender is not ListViewBase platformView)
				return;

			var container = GetItemContainer(args.OriginalSource as DependencyObject, platformView);
			var index = container == null ? -1 : platformView.IndexFromContainer(container);
			if (index >= 0 && index == platformView.SelectedIndex)
			{
				_deselectCandidate = container;
				_deselectCandidateItem = platformView.SelectedItem;
				_deselectCandidateIndex = index;
			}
		}

		void OnDeselectPointerCanceled(object sender, PointerRoutedEventArgs args) => ClearDeselectCandidate();

		void OnDeselectTapped(object sender, TappedRoutedEventArgs args) =>
			DeselectTappedItem(sender, args.OriginalSource as DependencyObject);

		void OnDeselectDoubleTapped(object sender, DoubleTappedRoutedEventArgs args) =>
			DeselectTappedItem(sender, args.OriginalSource as DependencyObject);

		void DeselectTappedItem(object sender, DependencyObject source)
		{
			var container = _deselectCandidate;
			var selectedItem = _deselectCandidateItem;
			var index = _deselectCandidateIndex;
			ClearDeselectCandidate();

			if (container == null ||
				ItemsView is not { SelectionMode: SelectionMode.SingleDeselect, IsEnabled: true, SelectedItem: not null } itemsView ||
				sender is not ListViewBase platformView ||
				!ReferenceEquals(selectedItem, platformView.SelectedItem) ||
				!ReferenceEquals(container, GetItemContainer(source, platformView)) ||
				platformView.IndexFromContainer(container) != index || platformView.SelectedIndex != index)
				return;

			itemsView.SelectedItem = null;
		}

		void ClearDeselectCandidate()
		{
			_deselectCandidate = null;
			_deselectCandidateItem = null;
			_deselectCandidateIndex = -1;
		}

		static SelectorItem GetItemContainer(DependencyObject source, ListViewBase platformView)
		{
			for (var current = source; current != null && !ReferenceEquals(current, platformView); current = VisualTreeHelper.GetParent(current))
			{
				if (current is SelectorItem container)
					return container;
			}
			return null;
		}

		public static void MapSelectedItem(SelectableItemsViewHandler<TItemsView> handler, SelectableItemsView itemsView)
		{
		}

		public static void MapSelectedItems(SelectableItemsViewHandler<TItemsView> handler, SelectableItemsView itemsView)
		{
		}

		public static void MapSelectionMode(SelectableItemsViewHandler<TItemsView> handler, SelectableItemsView itemsView)
		{
		}

		void UpdatePlatformSelection()
		{
			_ignorePlatformSelectionChange = true;

			switch (ListViewBase.SelectionMode)
			{
				case WASDKListViewSelectionMode.None:
					break;
				case WASDKListViewSelectionMode.Single:
					if (ItemsView != null)
					{
						if (ItemsView.SelectedItem == null)
						{
							ListViewBase.SelectedItem = null;
						}
						else
						{
							ListViewBase.SelectedItem =
								ListViewBase.Items.FirstOrDefault(item =>
								{
									if (item is ItemTemplateContext itemPair)
									{
										return object.Equals(itemPair.Item, ItemsView.SelectedItem);
									}
									else
									{
										return object.Equals(item, ItemsView.SelectedItem);
									}
								});
						}
					}

					break;
				case WASDKListViewSelectionMode.Multiple:
					ListViewBase.SelectedItems.Clear();
					foreach (var nativeItem in ListViewBase.Items)
					{
						if (nativeItem is ItemTemplateContext itemPair && ItemsView.SelectedItems.Contains(itemPair.Item))
						{
							ListViewBase.SelectedItems.Add(nativeItem);
						}
						else if (ItemsView.SelectedItems.Contains(nativeItem))
						{
							ListViewBase.SelectedItems.Add(nativeItem);
						}
					}
					break;
				case WASDKListViewSelectionMode.Extended:
					break;
				default:
					break;
			}

			UpdateItemContentControlSelection(ListViewBase);
			_ignorePlatformSelectionChange = false;
		}

		void VirtualSelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			// When the selection changes within the SelectionChanged event, the new selection isn't immediately reflected in the view.
			// After the virtual selection is correctly updated, the flag is reset to enable future updates
			if (_ignoreVirtualSelectionChange)
			{
				_ignoreVirtualSelectionChange = false;
				return;
			}
			UpdatePlatformSelection();
		}

		void PlatformSelectionChanged(object sender, WASDKSelectionChangedEventArgs args)
		{
			if (sender is not ListViewBase platformView)
			{
				return;
			}

			UpdateVirtualSelection(platformView);
		}

		void UpdateVirtualSelection(ListViewBase platformView)
		{
			if (_ignorePlatformSelectionChange ||
				!ReferenceEquals(((IElementHandler)this).PlatformView, platformView) ||
				((IElementHandler)this).VirtualView is null)
			{
				return;
			}

			switch (platformView.SelectionMode)
			{
				case WASDKListViewSelectionMode.None:
					break;
				case WASDKListViewSelectionMode.Single:
					UpdateVirtualSingleSelection(platformView);
					break;
				case WASDKListViewSelectionMode.Multiple:
					UpdateVirtualMultipleSelection(platformView);
					break;
				default:
					break;
			}

			if (!ReferenceEquals(((IElementHandler)this).PlatformView, platformView))
			{
				return;
			}

			UpdateItemContentControlSelection(platformView);
		}

		void UpdateVirtualSingleSelection(ListViewBase platformView)
		{
			var selectedItem = platformView.SelectedItem is ItemTemplateContext itemPair
				? itemPair.Item
				: platformView.SelectedItem;

			if (ItemsView != null)
			{
				_ignoreVirtualSelectionChange = true;
				ItemsView.SelectedItem = selectedItem;

				_ignoreVirtualSelectionChange = false;
			}
		}

		void UpdateVirtualMultipleSelection(ListViewBase platformView)
		{
			ItemsView.SelectionChanged -= VirtualSelectionChanged;

			var selection = new List<object>();
			for (int n = 0; n < platformView.SelectedItems.Count; n++)
			{
				var item = platformView.SelectedItems[n];
				selection.Add(item is ItemTemplateContext itc ? itc.Item : item);
			}

			ItemsView.UpdateSelectedItems(selection);

			ItemsView.SelectionChanged += VirtualSelectionChanged;
		}

		void UpdateItemContentControlSelection(ListViewBase platformView)
		{
			var formsItemContentControls = platformView.GetChildren<ItemContentControl>();

			foreach (var formsItemContentControl in formsItemContentControls)
			{
				bool isSelected = object.Equals(ItemsView.SelectedItem, formsItemContentControl.FormsDataContext) || ItemsView.SelectedItems.Contains(formsItemContentControl.FormsDataContext);
				formsItemContentControl.UpdateIsSelected(isSelected);
			}
		}

		protected override void UpdateItemsLayout()
		{
			_ignorePlatformSelectionChange = true;

			base.UpdateItemsLayout();
			_ignorePlatformSelectionChange = false;
		}

		protected override void UpdateItemsSource()
		{
			_ignorePlatformSelectionChange = true;

			base.UpdateItemsSource();
			UpdatePlatformSelection();

			_ignorePlatformSelectionChange = false;
		}

		partial class SelectionModeConvert : Microsoft.UI.Xaml.Data.IValueConverter
		{
			readonly SelectableItemsView _itemsView;

			public SelectionModeConvert(SelectableItemsView itemsView) => _itemsView = itemsView;

			public object Convert(object value, Type targetType, object parameter, string language)
			{
				var formSelectionMode = (SelectionMode)value;
				switch (formSelectionMode)
				{
					case SelectionMode.None:
						return WASDKListViewSelectionMode.None;
					case SelectionMode.Single:
					case SelectionMode.SingleDeselect:
						return WASDKListViewSelectionMode.Single;
					case SelectionMode.Multiple:
						return WASDKListViewSelectionMode.Multiple;
					default:
						return WASDKListViewSelectionMode.None;
				}
			}

			public object ConvertBack(object value, Type targetType, object parameter, string language)
			{
				var uwpListViewSelectionMode = (WASDKListViewSelectionMode)value;
				switch (uwpListViewSelectionMode)
				{
					case WASDKListViewSelectionMode.None:
						return SelectionMode.None;
					case WASDKListViewSelectionMode.Single:
						return _itemsView.SelectionMode == SelectionMode.SingleDeselect
							? SelectionMode.SingleDeselect : SelectionMode.Single;
					case WASDKListViewSelectionMode.Multiple:
						return SelectionMode.Multiple;
					case WASDKListViewSelectionMode.Extended:
						return SelectionMode.None;
					default:
						return SelectionMode.None;
				}
			}
		}
	}
}
