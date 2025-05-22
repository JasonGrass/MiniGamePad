using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GamePad.Interactive.Utils;

public interface IDispatcherHelper
{
    void Invoke(Action action);
}
