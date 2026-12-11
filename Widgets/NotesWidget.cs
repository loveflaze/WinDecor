using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WinDecor.Widgets
{
    /// <summary>Заметки на рабочем столе. Текст сохраняется автоматически.</summary>
    internal sealed class NotesWidget : WidgetWindow
    {
        public NotesWidget() : base("notes", "Заметки")
        {
            var root = new StackPanel();
            var title = Text("Заметки", 13, FontWeights.SemiBold, 0.7);
            title.Margin = new Thickness(0, 0, 0, 6);
            root.Children.Add(title);

            var box = new TextBox
            {
                Text = App.Settings.NotesText,
                AcceptsReturn = true,
                AcceptsTab = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Width = 230,
                MinHeight = 120,
                MaxHeight = 320,
                FontSize = 14,
                Padding = new Thickness(6),
                Foreground = Brushes.White,
                CaretBrush = Brushes.White,
                Background = new SolidColorBrush(Color.FromArgb(0x18, 255, 255, 255)),
                BorderThickness = new Thickness(0)
            };
            box.TextChanged += (_, _) =>
            {
                App.Settings.NotesText = box.Text;
                App.Settings.Save();
            };
            root.Children.Add(box);
            Card.Child = root;
        }
    }
}
