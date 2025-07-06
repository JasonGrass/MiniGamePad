using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GamePad.Interactive.Utils;

public interface IMessageBoxHelper
{
    Task<MessageBoxResult> ShowMessageBox(string message, string title, MessageBoxOption option);
}

public record MessageBoxOption
{
    public MessageBoxType MessageBoxType { get; set; } = MessageBoxType.Ok;

    public string? PrimaryButtonText { get; set; }

    public string? SecondaryButtonText { get; set; }

    public string? CloseButtonText { get; set; }
}

public enum MessageBoxType
{
    None,
    YesNo,
    OkCancel,
    Ok,
    YesNoCancel,
}

public enum MessageBoxResult
{
    None = 0,
    Ok = 1,
    No = 2,
    Cancel = 3,
}
