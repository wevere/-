using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Nastiks.Helpers;

namespace Nastiks.Views.Pages
{
    public partial class EnergyObjectsView : UserControl
    {
        private string _lastSortMember;
        private ListSortDirection _lastDirection = ListSortDirection.Ascending;

        public EnergyObjectsView()
        {
            InitializeComponent();
        }

        private void OnGridViewColumnHeaderClicked(object sender, System.Windows.RoutedEventArgs e)
        {
            var header = e.OriginalSource as GridViewColumnHeader;
            if (header == null || header.Column == null || header.Column.DisplayMemberBinding == null)
            {
                return;
            }

            var binding = header.Column.DisplayMemberBinding as System.Windows.Data.Binding;
            if (binding == null || binding.Path == null)
            {
                return;
            }

            var member = binding.Path.Path;
            var direction = _lastSortMember == member && _lastDirection == ListSortDirection.Ascending
                ? ListSortDirection.Descending
                : ListSortDirection.Ascending;

            _lastSortMember = member;
            _lastDirection = direction;
            GridViewSortHelper.ApplySort(sender as ListView, member, direction);
        }
    }
}
