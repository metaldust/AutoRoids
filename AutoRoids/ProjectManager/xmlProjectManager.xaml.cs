using System.Collections.Generic;
using AutoRoids.CustomClass.ProjectManager;
using System.Windows;
using System.Windows.Controls;

namespace AutoRoids.ProjectManager
{
    /// <summary>
    /// Interaction logic for xmlProjectManager.xaml
    /// </summary>
    public partial class xmlProjectManager : UserControl
    {
        /// <summary>
        /// Initializes the project manager control and loads sample tree/list data.
        /// </summary>
        public xmlProjectManager()
        {
            InitializeComponent();

            LoadTestData();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
        }

        private void LoadTestData()
        {
            var categories = new List<Category>
            {
                new Category { Name = "Category 1", Items = { new Item { Name = "Item 1", Description = "Description 1" }, new Item { Name = "Item 2", Description = "Description 2" } } },
                new Category { Name = "Category 2", Items = { new Item { Name = "Item 3", Description = "Description 3" }, new Item { Name = "Item 4", Description = "Description 4" } } }
            };

            treeView.ItemsSource = categories;
        }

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