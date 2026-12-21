using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace AutoRoids
{
    /// <summary>
    /// Interaction logic for xmlProjectManager.xaml
    /// </summary>
    public partial class xmlProjectManager : UserControl
    {
        // Initializes the project manager control and loads sample tree data.
        public xmlProjectManager()
        {
            InitializeComponent();

            LoadTestData();
        }

        // Handles control load notifications; no load-time setup is currently required.
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
        }

        // Builds and assigns the sample categories and items displayed in the tree view.
        private void LoadTestData()
        {
            var categories = new List<Category>
            {
                new Category { Name = "Category 1", Items = { new Item { Name = "Item 1", Description = "Description 1" }, new Item { Name = "Item 2", Description = "Description 2" } } },
                new Category { Name = "Category 2", Items = { new Item { Name = "Item 3", Description = "Description 3" }, new Item { Name = "Item 4", Description = "Description 4" } } }
            };

            treeView.ItemsSource = categories;
        }

        // Updates the item list when a category is selected in the tree view.
        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            var selectedCategory = treeView.SelectedItem as Category;
            if (selectedCategory != null)
            {
                listView.ItemsSource = selectedCategory.Items;
            }
        }
    }
}