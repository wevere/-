using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;

namespace Nastiks.Helpers
{
    public static class GridViewSortHelper
    {
        public static void ApplySort(ListView listView, string sortMemberPath, ListSortDirection direction)
        {
            if (listView == null || string.IsNullOrWhiteSpace(sortMemberPath))
            {
                return;
            }

            var view = CollectionViewSource.GetDefaultView(listView.ItemsSource);
            if (view == null)
            {
                return;
            }

            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new SortDescription(sortMemberPath, direction));
            view.Refresh();
        }
    }
}
