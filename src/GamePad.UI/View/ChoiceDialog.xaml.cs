using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Pad = GamePad.Controller.SimplePadButtonType;

namespace GamePad.UI.View;

public partial class ChoiceDialog : Overlay
{
    public ChoiceDialog(string title, string primary, string? secondary = null)
    {
        InitializeComponent();
        Heading.Text = title;
        Primary.Content = primary;
        Secondary.Content = secondary;
        if (secondary == null) Secondary.Visibility = Visibility.Collapsed;
        Loaded += (_, _) => (secondary == null ? CancelButton : Primary).Focus();
    }

    public void OnPad(Pad key)
    {
        if (key == Pad.B) { Finish(); return; }
        if (!Options.IsKeyboardFocusWithin || Keyboard.FocusedElement is not Button selected) return;
        if (key == Pad.A) Choose(selected, new RoutedEventArgs());
        else if (key is Pad.Left or Pad.Up or Pad.Right or Pad.Down)
            selected.MoveFocus(new(key is Pad.Left or Pad.Up ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next));
    }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Left or Key.Up or Key.Right or Key.Down)
        {
            e.Handled = true;
            OnPad(e.Key is Key.Left or Key.Up ? Pad.Up : Pad.Down);
        }
        else if (e.Key == Key.Enter && e.IsRepeat) e.Handled = true;
    }

    private void Choose(object sender, RoutedEventArgs e)
    {
        Finish(sender == Primary ? true : sender == Secondary ? false : null);
    }
}
