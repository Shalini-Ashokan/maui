#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using Foundation;
using Microsoft.Maui.Controls.Handlers.Items;
using Microsoft.Maui.Controls.Platform;
using ObjCRuntime;
using UIKit;

namespace Microsoft.Maui.Controls.Handlers.Items2
{
	public class SelectableItemsViewController2<TItemsView> : StructuredItemsViewController2<TItemsView>
		where TItemsView : SelectableItemsView
	{
		bool _updateSelectionWhenAttached;

#if MACCATALYST
		static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SelectableItemsViewController2<TItemsView>, PendingDeselection> s_pendingDeselections = new();
#endif

		public SelectableItemsViewController2(TItemsView selectableItemsView, UICollectionViewLayout layout)
			: base(selectableItemsView, layout)
		{
		}

		protected override UICollectionViewDelegateFlowLayout CreateDelegator()
		{
			return new SelectableItemsViewDelegator2<TItemsView, SelectableItemsViewController2<TItemsView>>(ItemsViewLayout, this);
		}

		// _Only_ called if the user initiates the selection change; will not be called for programmatic selection
		public override void ItemSelected(UICollectionView collectionView, NSIndexPath indexPath)
		{
			if (ItemsView?.ItemsSource is null || !ItemsView.IsEnabled)
			{
				return;
			}
#if MACCATALYST
			// Catalyst can report a select for the same item immediately after its deselect.
			s_pendingDeselections.TryGetValue(this, out var pending);
			bool duplicateSelection = pending?.Item != null
				&& ItemsView.SelectionMode == SelectionMode.SingleDeselect
				&& ReferenceEquals(pending.ItemsSource, ItemsView.ItemsSource)
				&& indexPath.Section == pending.Section
				&& indexPath.Item == pending.ItemIndex
				&& Equals(pending.Item, GetItemAtIndex(indexPath));
			var deselectedItem = pending?.Item;
			pending?.Clear();
			if (duplicateSelection)
			{
				if (!Equals(ItemsView.SelectedItem, deselectedItem))
					collectionView.DeselectItem(indexPath, false);
				return;
			}
#endif
			FormsSelectItem(indexPath);
		}

		// _Only_ called if the user initiates the selection change; will not be called for programmatic selection
		public override void ItemDeselected(UICollectionView collectionView, NSIndexPath indexPath)
		{
			if (ItemsView?.ItemsSource is null || !ItemsView.IsEnabled)
			{
				return;
			}
#if MACCATALYST
			s_pendingDeselections.TryGetValue(this, out var pending);
			pending?.Clear();
			if (ItemsView.SelectionMode == SelectionMode.SingleDeselect
				&& ItemsView.SelectedItem is object selectedItem
				&& Equals(selectedItem, GetItemAtIndex(indexPath)))
			{
				pending ??= s_pendingDeselections.GetValue(this, static _ => new PendingDeselection());
				pending.Set(indexPath, selectedItem, ItemsView.ItemsSource);
			}
#endif
			FormsDeselectItem(indexPath);
		}

#if MACCATALYST
		sealed class PendingDeselection
		{
			readonly Action _clearOnNextTurn;
			bool _cleanupScheduled;

			public nint Section;
			public nint ItemIndex;
			public object Item;
			public object ItemsSource;

			public PendingDeselection() => _clearOnNextTurn = ClearOnNextTurn;

			public void Set(NSIndexPath indexPath, object item, object itemsSource)
			{
				Section = indexPath.Section;
				ItemIndex = indexPath.Item;
				Item = item;
				ItemsSource = itemsSource;
				if (!_cleanupScheduled)
				{
					_cleanupScheduled = true;
					CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(_clearOnNextTurn);
				}
			}

			public void Clear()
			{
				Item = null;
				ItemsSource = null;
			}

			void ClearOnNextTurn()
			{
				Clear();
				_cleanupScheduled = false;
			}
		}
#endif

		// Called by Forms to mark an item selected 
		internal void SelectItem(object selectedItem)
		{
			if (ItemsView?.ItemsSource is not object originalSource)
			{
				return;
			}

			var index = GetIndexForItem(selectedItem);

			if (index.Section > -1 && index.Item > -1)
			{
				// Ensure the selected index is updated after the collection view's items generation is completed
				if (!CollectionView.IsLoaded())
				{
					_updateSelectionWhenAttached = true;
				}
				else
				{
					ValidateAndSelectItem(selectedItem, originalSource);
				}
			}
		}

		private protected override void AttachingToWindow()
		{
			base.AttachingToWindow();

			if (!_updateSelectionWhenAttached)
			{
				return;
			}

			_updateSelectionWhenAttached = false;
			UpdatePlatformSelection();
		}

		private void ValidateAndSelectItem(object selectedItem, object originalSource)
		{
			// Ensure ItemsSource hasn't been disposed
			if (ItemsSource is Items.EmptySource)
			{
				return;
			}

			// Exit if the ItemsSource reference no longer matches the one captured at invocation.
			if (!ReferenceEquals(ItemsView.ItemsSource, originalSource))
			{
				return;
			}

			// Recalculate the index for the selectedItem now that the collection may have changed.(Adding, deleting etc..)
			var updatedIndex = GetIndexForItem(selectedItem);
			if (updatedIndex.Section < 0 || updatedIndex.Item < 0)
			{
				return;
			}

			// Retrieve the current item at that index and verify it still equals the intended selection.
			var liveItem = GetItemAtIndex(updatedIndex);
			if (!Equals(liveItem, selectedItem))
			{
				return;
			}

			CollectionView.SelectItem(updatedIndex, true, UICollectionViewScrollPosition.None);
		}

		// Called by Forms to clear the native selection
		internal void ClearSelection()
		{
			if (ItemsView?.ItemsSource is null)
			{
				return;
			}

			var selectedItemIndexes = CollectionView.GetIndexPathsForSelectedItems();

			foreach (var index in selectedItemIndexes)
			{
				CollectionView.DeselectItem(index, true);
			}
		}

		void FormsSelectItem(NSIndexPath indexPath)
		{
			var mode = ItemsView.SelectionMode;

			switch (mode)
			{
				case SelectionMode.None:
					break;
				case SelectionMode.Single:
					ItemsView.SelectedItem = GetItemAtIndex(indexPath);
					break;
				case SelectionMode.SingleDeselect:
					DeselectOtherItems(indexPath);
					ItemsView.SelectedItem = GetItemAtIndex(indexPath);
					break;
				case SelectionMode.Multiple:
					ItemsView.SelectedItems.Add(GetItemAtIndex(indexPath));
					break;
			}
		}

		void FormsDeselectItem(NSIndexPath indexPath)
		{
			var mode = ItemsView.SelectionMode;

			switch (mode)
			{
				case SelectionMode.None:
					break;
				case SelectionMode.Single:
					break;
				case SelectionMode.SingleDeselect:
					ItemsView.SelectedItem = null;
					break;
				case SelectionMode.Multiple:
					ItemsView.SelectedItems.Remove(GetItemAtIndex(indexPath));
					break;
			}
		}

		internal void UpdatePlatformSelection()
		{
			if (ItemsView?.ItemsSource is null)
			{
				return;
			}

			var mode = ItemsView.SelectionMode;

			switch (mode)
			{
				case SelectionMode.None:
					return;
				case SelectionMode.Single:
				case SelectionMode.SingleDeselect:
					var selectedItem = ItemsView.SelectedItem;

					if (selectedItem != null)
					{
						if (mode == SelectionMode.SingleDeselect)
							DeselectOtherItems(GetIndexForItem(selectedItem));
						SelectItem(selectedItem);
					}
					else
					{
						// SelectedItem has been set to null; if an item is selected, we need to de-select it
						ClearSelection();
					}

					return;
				case SelectionMode.Multiple:
					SynchronizePlatformSelectionWithSelectedItems();
					break;
			}
		}

		internal void UpdateSelectionMode()
		{
#if MACCATALYST
			if (s_pendingDeselections.TryGetValue(this, out var pending))
				pending.Clear();
#endif
			var mode = ItemsView.SelectionMode;
			var isEnabled = ItemsView.IsEnabled;

			switch (mode)
			{
				case SelectionMode.None:
					CollectionView.AllowsSelection = false;
					CollectionView.AllowsMultipleSelection = false;
					ClearsSelectionOnViewWillAppear = true;
					break;
				case SelectionMode.Single:
					CollectionView.AllowsSelection = isEnabled;
					CollectionView.AllowsMultipleSelection = false;
					ClearsSelectionOnViewWillAppear = false;
					break;
				case SelectionMode.SingleDeselect:
					CollectionView.AllowsSelection = isEnabled;
					CollectionView.AllowsMultipleSelection = isEnabled;
					ClearsSelectionOnViewWillAppear = false;
					break;
				case SelectionMode.Multiple:
					CollectionView.AllowsSelection = isEnabled;
					CollectionView.AllowsMultipleSelection = isEnabled;
					ClearsSelectionOnViewWillAppear = false;
					break;
			}

			UpdatePlatformSelection();
			CollectionView.UpdateAccessibilityTraits(ItemsView);
		}

		void DeselectOtherItems(NSIndexPath selectedIndex)
		{
			foreach (var index in CollectionView.GetIndexPathsForSelectedItems())
			{
				if (!index.Equals(selectedIndex))
					CollectionView.DeselectItem(index, false);
			}
		}

		void SynchronizePlatformSelectionWithSelectedItems()
		{
			var selectedItems = ItemsView.SelectedItems.ToHashSet();
			var selectedIndexPaths = CollectionView.GetIndexPathsForSelectedItems();

			foreach (var path in selectedIndexPaths)
			{
				var itemAtPath = GetItemAtIndex(path);
				if (!selectedItems.Contains(itemAtPath))
				{
					CollectionView.DeselectItem(path, true);
				}
				else
				{
					selectedItems.Remove(itemAtPath);
				}
			}

			foreach (var item in selectedItems)
			{
				SelectItem(item);
			}
		}
	}
}
