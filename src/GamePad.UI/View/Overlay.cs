using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GamePad.UI.View;

public class Overlay : UserControl
{
    private readonly TaskCompletionSource<bool?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task<bool?> Completion => _result.Task;
    protected void Finish(bool? result = null) => _result.TrySetResult(result);
    protected void Cancel(object sender, RoutedEventArgs args) => Finish();

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; Finish(); }
        base.OnPreviewKeyDown(e);
    }
}
