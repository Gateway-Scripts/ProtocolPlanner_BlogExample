using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;
using VMS.TPS.Common.Model.API;

namespace ProtocolPlanner.Services
{
    public class ESAPIWorker
    {
        private readonly ScriptContext _scriptContext;
        private readonly Dispatcher _dispatcher;

        public ESAPIWorker(ScriptContext scriptContext)
        {
            _scriptContext = scriptContext;
            _dispatcher = Dispatcher.CurrentDispatcher;
        }

        public void Run(Action<ScriptContext> a)
        {
            _dispatcher.BeginInvoke(a, _scriptContext);
        }
    }
}
