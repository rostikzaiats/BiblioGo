using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BiblioGo.Wpf.Behaviors
{
    // Прикріплена властивість для таблиць зі списками: подвійний клік по рядку або Enter на вибраному рядку
    // виконує Command, параметр команди — елемент рядка (книга). Так однакова поведінка підключається
    // до будь-якої таблиці одним рядком у XAML і працює і з MVVM, і з вікнами без ViewModel:
    //   behaviors:DataGridRowActivation.Command="{Binding OpenBookDetailsCommand}"
    public static class DataGridRowActivation
    {
        public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
            "Command",
            typeof(ICommand),
            typeof(DataGridRowActivation),
            new PropertyMetadata(null, OnCommandChanged));

        public static ICommand? GetCommand(DependencyObject element)
        {
            return (ICommand?)element.GetValue(CommandProperty);
        }

        public static void SetCommand(DependencyObject element, ICommand? value)
        {
            element.SetValue(CommandProperty, value);
        }

        private static void OnCommandChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
        {
            if (element is not DataGrid grid)
            {
                return;
            }

            grid.MouseDoubleClick -= OnMouseDoubleClick;
            grid.PreviewKeyDown -= OnPreviewKeyDown;

            if (e.NewValue is not null)
            {
                grid.MouseDoubleClick += OnMouseDoubleClick;
                grid.PreviewKeyDown += OnPreviewKeyDown;
            }
        }

        // Реагуємо лише на подвійний клік саме по рядку, а не по заголовку колонки чи смузі прокрутки
        private static void OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var grid = (DataGrid)sender;
            if (e.ChangedButton != MouseButton.Left || e.OriginalSource is not DependencyObject source)
            {
                return;
            }

            if (ItemsControl.ContainerFromElement(grid, source) is DataGridRow row)
            {
                e.Handled = TryExecute(grid, row.Item);
            }
        }

        // Enter відкриває вибраний рядок. Handled — щоб Enter не натиснув ще й кнопку за замовчуванням у вікні
        private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            var grid = (DataGrid)sender;
            if (e.Key != Key.Enter || grid.SelectedItem is null)
            {
                return;
            }

            e.Handled = TryExecute(grid, grid.SelectedItem);
        }

        private static bool TryExecute(DataGrid grid, object item)
        {
            var command = GetCommand(grid);
            if (command is null || !command.CanExecute(item))
            {
                return false;
            }

            command.Execute(item);
            return true;
        }
    }
}
