using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;
using ProtocolPlanner.Views;
using ProtocolPlanner.ViewModels;
using ClinicalTemplateReader;
using System.Threading;
using ProtocolPlanner.Services;
using System.Windows.Threading;

// TODO: Replace the following version attributes by creating AssemblyInfo.cs. You can do this in the properties of the Visual Studio project.
[assembly: AssemblyVersion("1.0.0.1")]
[assembly: AssemblyFileVersion("1.0.0.1")]
[assembly: AssemblyInformationalVersion("1.0")]

// TODO: Uncomment the following line if the script requires write access.
// [assembly: ESAPIScript(IsWriteable = true)]

namespace VMS.TPS
{
    public class Script
    {
        public Script()
        {
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void Execute(ScriptContext context)
        {
            // TODO : Add here the code that is called when the script is launched from Eclipse.
            // The ESAPI worker needs to be created in the main thread
            var esapiWorker = new ESAPIWorker(context);

            // This new queue of tasks will prevent the script
            // for exiting until the new window is closed
            DispatcherFrame frame = new DispatcherFrame();
            ClinicalTemplate clinicalTemplate = new ClinicalTemplate("Master-AE.vic.com");

            RunOnNewStaThread(() =>
            {
                // This method won't return until the window is closed
                InitializeAndStartMainWindow(esapiWorker, clinicalTemplate);

                // End the queue so that the script can exit
                frame.Continue = false;
            });

            // Start the new queue, waiting until the window is closed
            Dispatcher.PushFrame(frame);
        }
        private void RunOnNewStaThread(Action a)
        {
            Thread thread = new Thread(() => a());
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
        }
        private void InitializeAndStartMainWindow(ESAPIWorker esapiWorker, ClinicalTemplate template)
        {
            var viewModel = new MainViewModel(esapiWorker, template);
            var view = new MainView();
            view.DataContext = viewModel;
            Window window = new Window()
            {
                Height = 850,
                Width = 1050
            };
            window.Content = view;
            window.ShowDialog();
        }
    }
}
